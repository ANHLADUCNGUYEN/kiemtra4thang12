using System.Data;
using Microsoft.Data.SqlClient;
using BilliardsClub.DTO;

namespace BilliardsClub.DAL;

public class HoaDonDAL
{
    /// <summary>
    /// Lấy hóa đơn chưa thanh toán (TrangThai = 0) của một bàn.
    /// </summary>
    public HoaDonDTO? GetOpenInvoiceByTable(int maBan)
    {
        const string sql = @"
            SELECT TOP 1 MaHD, MaBan, GioBatDau, GioKetThuc, TienGioChoi, TienDichVu, GiamGia, TrangThai
            FROM HoaDon
            WHERE MaBan = @MaBan AND TrangThai = 0
            ORDER BY MaHD DESC";

        using var conn = DBConnection.GetConnection();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@MaBan", SqlDbType.Int).Value = maBan;
        conn.Open();
        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return new HoaDonDTO
        {
            MaHD = reader.GetInt32(reader.GetOrdinal("MaHD")),
            MaBan = reader.GetInt32(reader.GetOrdinal("MaBan")),
            GioBatDau = reader.GetDateTime(reader.GetOrdinal("GioBatDau")),
            GioKetThuc = reader.IsDBNull(reader.GetOrdinal("GioKetThuc"))
                ? null
                : reader.GetDateTime(reader.GetOrdinal("GioKetThuc")),
            TienGioChoi = reader.GetDecimal(reader.GetOrdinal("TienGioChoi")),
            TienDichVu = reader.GetDecimal(reader.GetOrdinal("TienDichVu")),
            GiamGia = reader.GetDecimal(reader.GetOrdinal("GiamGia")),
            TrangThai = reader.GetBoolean(reader.GetOrdinal("TrangThai"))
        };
    }

    /// <summary>
    /// Mở bàn mới bằng Transaction: tạo HoaDon và cập nhật BanBida.TrangThai = N'Đang chơi'.
    /// </summary>
    public int OpenTable(int maBan)
    {
        using var conn = DBConnection.GetConnection();
        conn.Open();
        using SqlTransaction transaction = conn.BeginTransaction();
        try
        {
            const string checkSql = "SELECT TrangThai FROM BanBida WITH (UPDLOCK) WHERE MaBan = @MaBan";
            using (var checkCmd = new SqlCommand(checkSql, conn, transaction))
            {
                checkCmd.Parameters.Add("@MaBan", SqlDbType.Int).Value = maBan;
                object? statusObj = checkCmd.ExecuteScalar();
                if (statusObj == null)
                {
                    throw new InvalidOperationException("Không tìm thấy bàn được chọn.");
                }

                string status = Convert.ToString(statusObj) ?? string.Empty;
                if (status != "Trống")
                {
                    throw new InvalidOperationException($"Bàn hiện đang ở trạng thái '{status}', không thể mở.");
                }
            }

            int newMaHD;
            const string insertSql = @"
                INSERT INTO HoaDon (MaBan, GioBatDau, TienGioChoi, TienDichVu, GiamGia, TrangThai)
                VALUES (@MaBan, GETDATE(), 0, 0, 0, 0);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";
            using (var insertCmd = new SqlCommand(insertSql, conn, transaction))
            {
                insertCmd.Parameters.Add("@MaBan", SqlDbType.Int).Value = maBan;
                newMaHD = Convert.ToInt32(insertCmd.ExecuteScalar());
            }

            const string updateTableSql = "UPDATE BanBida SET TrangThai = N'Đang chơi' WHERE MaBan = @MaBan";
            using (var updateCmd = new SqlCommand(updateTableSql, conn, transaction))
            {
                updateCmd.Parameters.Add("@MaBan", SqlDbType.Int).Value = maBan;
                updateCmd.ExecuteNonQuery();
            }

            transaction.Commit();
            return newMaHD;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    /// <summary>
    /// Chuyển bàn bằng Transaction: đổi MaBan trong HoaDon và đảo trạng thái 2 bàn.
    /// </summary>
    public void TransferTable(int maHD, int fromMaBan, int toMaBan)
    {
        using var conn = DBConnection.GetConnection();
        conn.Open();
        using SqlTransaction transaction = conn.BeginTransaction();
        try
        {
            const string checkTargetSql = "SELECT TrangThai FROM BanBida WITH (UPDLOCK) WHERE MaBan = @ToMaBan";
            using (var checkCmd = new SqlCommand(checkTargetSql, conn, transaction))
            {
                checkCmd.Parameters.Add("@ToMaBan", SqlDbType.Int).Value = toMaBan;
                string? targetStatus = Convert.ToString(checkCmd.ExecuteScalar());
                if (targetStatus != "Trống")
                {
                    throw new InvalidOperationException("Bàn đích không ở trạng thái Trống.");
                }
            }

            const string updateHdSql = "UPDATE HoaDon SET MaBan = @ToMaBan WHERE MaHD = @MaHD AND TrangThai = 0";
            using (var hdCmd = new SqlCommand(updateHdSql, conn, transaction))
            {
                hdCmd.Parameters.Add("@ToMaBan", SqlDbType.Int).Value = toMaBan;
                hdCmd.Parameters.Add("@MaHD", SqlDbType.Int).Value = maHD;
                if (hdCmd.ExecuteNonQuery() == 0)
                {
                    throw new InvalidOperationException("Hóa đơn không còn ở trạng thái chưa thanh toán.");
                }
            }

            const string freeOldSql = "UPDATE BanBida SET TrangThai = N'Trống' WHERE MaBan = @FromMaBan";
            using (var oldCmd = new SqlCommand(freeOldSql, conn, transaction))
            {
                oldCmd.Parameters.Add("@FromMaBan", SqlDbType.Int).Value = fromMaBan;
                oldCmd.ExecuteNonQuery();
            }

            const string occupyNewSql = "UPDATE BanBida SET TrangThai = N'Đang chơi' WHERE MaBan = @ToMaBan";
            using (var newCmd = new SqlCommand(occupyNewSql, conn, transaction))
            {
                newCmd.Parameters.Add("@ToMaBan", SqlDbType.Int).Value = toMaBan;
                newCmd.ExecuteNonQuery();
            }

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    /// <summary>
    /// Mô hình ngắt kết nối (Disconnected Model): Nạp chi tiết hóa đơn vào DataTable qua SqlDataAdapter.
    /// </summary>
    public DataTable GetOrderDetailsDataTable(int maHD)
    {
        const string sql = @"
            SELECT ct.MaHD, ct.MaDV, dv.TenDV, dv.LoaiDV, ct.SoLuong, ct.DonGia
            FROM ChiTietHoaDon ct
            INNER JOIN MenuDichVu dv ON ct.MaDV = dv.MaDV
            WHERE ct.MaHD = @MaHD
            ORDER BY dv.TenDV";

        var dt = new DataTable("ChiTietHoaDon");
        using var conn = DBConnection.GetConnection();
        using var adapter = new SqlDataAdapter(sql, conn);
        adapter.SelectCommand.Parameters.Add("@MaHD", SqlDbType.Int).Value = maHD;
        adapter.Fill(dt);

        // Khóa chính tổ hợp trên DataTable và cột tính toán ThanhTien
        if (dt.Columns.Contains("MaHD") && dt.Columns.Contains("MaDV"))
        {
            dt.PrimaryKey = new[] { dt.Columns["MaHD"]!, dt.Columns["MaDV"]! };
        }

        if (!dt.Columns.Contains("ThanhTien"))
        {
            var colThanhTien = new DataColumn("ThanhTien", typeof(decimal), "SoLuong * DonGia");
            dt.Columns.Add(colThanhTien);
        }

        return dt;
    }

    /// <summary>
    /// Đồng bộ các thay đổi (Added / Modified / Deleted) trên DataTable về SQL Server bằng SqlDataAdapter.
    /// </summary>
    public void SyncOrderDetailsDisconnected(DataTable dt)
    {
        using var conn = DBConnection.GetConnection();
        using var adapter = new SqlDataAdapter();

        var insertCmd = new SqlCommand(
            "INSERT INTO ChiTietHoaDon (MaHD, MaDV, SoLuong, DonGia) VALUES (@MaHD, @MaDV, @SoLuong, @DonGia)",
            conn);
        insertCmd.Parameters.Add("@MaHD", SqlDbType.Int, 0, "MaHD");
        insertCmd.Parameters.Add("@MaDV", SqlDbType.Int, 0, "MaDV");
        insertCmd.Parameters.Add("@SoLuong", SqlDbType.Int, 0, "SoLuong");
        insertCmd.Parameters.Add("@DonGia", SqlDbType.Decimal, 0, "DonGia");
        adapter.InsertCommand = insertCmd;

        var updateCmd = new SqlCommand(
            "UPDATE ChiTietHoaDon SET SoLuong = @SoLuong, DonGia = @DonGia WHERE MaHD = @MaHD AND MaDV = @MaDV",
            conn);
        updateCmd.Parameters.Add("@SoLuong", SqlDbType.Int, 0, "SoLuong");
        updateCmd.Parameters.Add("@DonGia", SqlDbType.Decimal, 0, "DonGia");
        updateCmd.Parameters.Add("@MaHD", SqlDbType.Int, 0, "MaHD").SourceVersion = DataRowVersion.Original;
        updateCmd.Parameters.Add("@MaDV", SqlDbType.Int, 0, "MaDV").SourceVersion = DataRowVersion.Original;
        adapter.UpdateCommand = updateCmd;

        var deleteCmd = new SqlCommand(
            "DELETE FROM ChiTietHoaDon WHERE MaHD = @MaHD AND MaDV = @MaDV",
            conn);
        deleteCmd.Parameters.Add("@MaHD", SqlDbType.Int, 0, "MaHD").SourceVersion = DataRowVersion.Original;
        deleteCmd.Parameters.Add("@MaDV", SqlDbType.Int, 0, "MaDV").SourceVersion = DataRowVersion.Original;
        adapter.DeleteCommand = deleteCmd;

        adapter.Update(dt);
    }

    /// <summary>
    /// Thanh toán hóa đơn bằng SqlTransaction:
    /// 1. Cập nhật HoaDon (GioKetThuc = GETDATE(), TienGioChoi, TienDichVu, GiamGia, TrangThai = 1).
    /// 2. Trừ TonKho trong MenuDichVu (bỏ qua LoaiDV = N'Phụ kiện').
    /// 3. Cập nhật BanBida.TrangThai = N'Trống'.
    /// 4. Commit nếu thành công hoặc Rollback nếu có lỗi.
    /// </summary>
    public void CheckoutWithTransaction(int maHD, int maBan, decimal tienGioChoi, decimal tienDichVu, decimal giamGia)
    {
        using var conn = DBConnection.GetConnection();
        conn.Open();
        using SqlTransaction transaction = conn.BeginTransaction();
        try
        {
            // Bước 1: Kiểm tra và cập nhật HoaDon
            const string updateHdSql = @"
                UPDATE HoaDon
                SET GioKetThuc = GETDATE(),
                    TienGioChoi = @TienGioChoi,
                    TienDichVu = @TienDichVu,
                    GiamGia = @GiamGia,
                    TrangThai = 1
                WHERE MaHD = @MaHD AND MaBan = @MaBan AND TrangThai = 0";

            using (var hdCmd = new SqlCommand(updateHdSql, conn, transaction))
            {
                hdCmd.Parameters.Add("@TienGioChoi", SqlDbType.Decimal).Value = tienGioChoi;
                hdCmd.Parameters.Add("@TienDichVu", SqlDbType.Decimal).Value = tienDichVu;
                hdCmd.Parameters.Add("@GiamGia", SqlDbType.Decimal).Value = giamGia;
                hdCmd.Parameters.Add("@MaHD", SqlDbType.Int).Value = maHD;
                hdCmd.Parameters.Add("@MaBan", SqlDbType.Int).Value = maBan;

                int affected = hdCmd.ExecuteNonQuery();
                if (affected == 0)
                {
                    throw new InvalidOperationException("Hóa đơn không hợp lệ hoặc đã được thanh toán trước đó.");
                }
            }

            // Bước 2: Duyệt ChiTietHoaDon và trừ TonKho (trừ nhóm Phụ kiện)
            const string itemsSql = @"
                SELECT ct.MaDV, ct.SoLuong, dv.TenDV, dv.LoaiDV, dv.TonKho
                FROM ChiTietHoaDon ct
                INNER JOIN MenuDichVu dv WITH (UPDLOCK) ON ct.MaDV = dv.MaDV
                WHERE ct.MaHD = @MaHD";

            var itemsToDeduct = new List<(int MaDV, int SoLuong, string TenDV, string LoaiDV, int TonKho)>();
            using (var itemsCmd = new SqlCommand(itemsSql, conn, transaction))
            {
                itemsCmd.Parameters.Add("@MaHD", SqlDbType.Int).Value = maHD;
                using var reader = itemsCmd.ExecuteReader();
                while (reader.Read())
                {
                    itemsToDeduct.Add((
                        reader.GetInt32(0),
                        reader.GetInt32(1),
                        reader.GetString(2),
                        reader.GetString(3),
                        reader.GetInt32(4)
                    ));
                }
            }

            foreach (var item in itemsToDeduct)
            {
                if (string.Equals(item.LoaiDV, "Phụ kiện", StringComparison.OrdinalIgnoreCase))
                {
                    continue; // Bỏ qua trừ kho với Phụ kiện
                }

                if (item.TonKho < item.SoLuong)
                {
                    throw new InvalidOperationException(
                        $"Mặt hàng '{item.TenDV}' chỉ còn {item.TonKho} trong kho, không đủ để trừ {item.SoLuong}.");
                }

                const string deductSql = "UPDATE MenuDichVu SET TonKho = TonKho - @SoLuong WHERE MaDV = @MaDV";
                using var deductCmd = new SqlCommand(deductSql, conn, transaction);
                deductCmd.Parameters.Add("@SoLuong", SqlDbType.Int).Value = item.SoLuong;
                deductCmd.Parameters.Add("@MaDV", SqlDbType.Int).Value = item.MaDV;
                deductCmd.ExecuteNonQuery();
            }

            // Bước 3: Cập nhật trạng thái bàn về 'Trống'
            const string updateTableSql = "UPDATE BanBida SET TrangThai = N'Trống' WHERE MaBan = @MaBan";
            using (var tableCmd = new SqlCommand(updateTableSql, conn, transaction))
            {
                tableCmd.Parameters.Add("@MaBan", SqlDbType.Int).Value = maBan;
                tableCmd.ExecuteNonQuery();
            }

            // Bước 4: Commit transaction
            transaction.Commit();
        }
        catch
        {
            try
            {
                transaction.Rollback();
            }
            catch
            {
                // Bỏ qua lỗi phụ khi rollback nếu connection đã đóng
            }

            throw;
        }
    }
}
