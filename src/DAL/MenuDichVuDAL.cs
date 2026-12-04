using System.Data;
using Microsoft.Data.SqlClient;
using BilliardsClub.DTO;

namespace BilliardsClub.DAL;

public class MenuDichVuDAL
{
    public List<MenuDichVuDTO> GetAllMenu()
    {
        var list = new List<MenuDichVuDTO>();
        const string sql = @"
            SELECT MaDV, TenDV, LoaiDV, DonGia, TonKho
            FROM MenuDichVu
            ORDER BY LoaiDV, TenDV";

        using var conn = DBConnection.GetConnection();
        using var cmd = new SqlCommand(sql, conn);
        conn.Open();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(MapReader(reader));
        }

        return list;
    }

    public MenuDichVuDTO? GetById(int maDV)
    {
        const string sql = "SELECT MaDV, TenDV, LoaiDV, DonGia, TonKho FROM MenuDichVu WHERE MaDV = @MaDV";
        using var conn = DBConnection.GetConnection();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@MaDV", SqlDbType.Int).Value = maDV;
        conn.Open();
        using var reader = cmd.ExecuteReader();
        return reader.Read() ? MapReader(reader) : null;
    }

    public int Insert(MenuDichVuDTO item)
    {
        const string sql = @"
            INSERT INTO MenuDichVu (TenDV, LoaiDV, DonGia, TonKho)
            VALUES (@TenDV, @LoaiDV, @DonGia, @TonKho);
            SELECT CAST(SCOPE_IDENTITY() AS INT);";

        using var conn = DBConnection.GetConnection();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@TenDV", SqlDbType.NVarChar, 100).Value = item.TenDV.Trim();
        cmd.Parameters.Add("@LoaiDV", SqlDbType.NVarChar, 30).Value = item.LoaiDV;
        cmd.Parameters.Add("@DonGia", SqlDbType.Decimal).Value = item.DonGia;
        cmd.Parameters.Add("@TonKho", SqlDbType.Int).Value = item.TonKho;
        conn.Open();
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public bool Update(MenuDichVuDTO item)
    {
        const string sql = @"
            UPDATE MenuDichVu
            SET TenDV = @TenDV, LoaiDV = @LoaiDV, DonGia = @DonGia, TonKho = @TonKho
            WHERE MaDV = @MaDV";

        using var conn = DBConnection.GetConnection();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@MaDV", SqlDbType.Int).Value = item.MaDV;
        cmd.Parameters.Add("@TenDV", SqlDbType.NVarChar, 100).Value = item.TenDV.Trim();
        cmd.Parameters.Add("@LoaiDV", SqlDbType.NVarChar, 30).Value = item.LoaiDV;
        cmd.Parameters.Add("@DonGia", SqlDbType.Decimal).Value = item.DonGia;
        cmd.Parameters.Add("@TonKho", SqlDbType.Int).Value = item.TonKho;
        conn.Open();
        return cmd.ExecuteNonQuery() > 0;
    }

    public bool Delete(int maDV)
    {
        const string checkSql = "SELECT COUNT(*) FROM ChiTietHoaDon WHERE MaDV = @MaDV";
        const string deleteSql = "DELETE FROM MenuDichVu WHERE MaDV = @MaDV";

        using var conn = DBConnection.GetConnection();
        conn.Open();
        using (var checkCmd = new SqlCommand(checkSql, conn))
        {
            checkCmd.Parameters.Add("@MaDV", SqlDbType.Int).Value = maDV;
            int count = Convert.ToInt32(checkCmd.ExecuteScalar());
            if (count > 0)
            {
                throw new InvalidOperationException(
                    "Không thể xóa mặt hàng này vì đã phát sinh trong hóa đơn trước đó.");
            }
        }

        using var delCmd = new SqlCommand(deleteSql, conn);
        delCmd.Parameters.Add("@MaDV", SqlDbType.Int).Value = maDV;
        return delCmd.ExecuteNonQuery() > 0;
    }

    private static MenuDichVuDTO MapReader(SqlDataReader reader)
    {
        return new MenuDichVuDTO
        {
            MaDV = reader.GetInt32(reader.GetOrdinal("MaDV")),
            TenDV = reader.GetString(reader.GetOrdinal("TenDV")),
            LoaiDV = reader.GetString(reader.GetOrdinal("LoaiDV")),
            DonGia = reader.GetDecimal(reader.GetOrdinal("DonGia")),
            TonKho = reader.GetInt32(reader.GetOrdinal("TonKho"))
        };
    }
}
