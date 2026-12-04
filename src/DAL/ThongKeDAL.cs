using System.Data;
using Microsoft.Data.SqlClient;
using BilliardsClub.DTO;

namespace BilliardsClub.DAL;

public class ThongKeDAL
{
    private static DateTime NormalizeStart(DateTime from) => from.Date;
    private static DateTime NormalizeEndExclusive(DateTime to) => to.Date.AddDays(1);

    private static string? NormalizeLoaiBan(string? loaiBan) =>
        string.IsNullOrWhiteSpace(loaiBan) || loaiBan == "Tất cả bàn" ? null : loaiBan;

    public RevenueSummaryDTO GetRevenueSummary(DateTime fromDate, DateTime toDate, string? loaiBan = null)
    {
        DateTime start = NormalizeStart(fromDate);
        DateTime endEx = NormalizeEndExclusive(toDate);
        string? tableType = NormalizeLoaiBan(loaiBan);

        int days = Math.Max(1, (endEx - start).Days);
        DateTime prevStart = start.AddDays(-days);
        DateTime prevEndEx = start;

        const string sql = @"
            SELECT
                ISNULL(SUM(hd.TienGioChoi + hd.TienDichVu - hd.GiamGia), 0) AS TongDoanhThu,
                ISNULL(SUM(hd.TienGioChoi), 0) AS TongTienGioChoi,
                ISNULL(SUM(hd.TienDichVu), 0) AS TongTienDichVu,
                ISNULL(SUM(hd.GiamGia), 0) AS TongGiamGia,
                COUNT(*) AS SoLuotKhach
            FROM HoaDon hd
            INNER JOIN BanBida b ON hd.MaBan = b.MaBan
            WHERE hd.TrangThai = 1
              AND hd.GioKetThuc >= @Start AND hd.GioKetThuc < @EndEx
              AND (@LoaiBan IS NULL OR b.LoaiBan = @LoaiBan);

            SELECT
                ISNULL(SUM(hd.TienGioChoi + hd.TienDichVu - hd.GiamGia), 0) AS DoanhThuKyTruoc
            FROM HoaDon hd
            INNER JOIN BanBida b ON hd.MaBan = b.MaBan
            WHERE hd.TrangThai = 1
              AND hd.GioKetThuc >= @PrevStart AND hd.GioKetThuc < @PrevEndEx
              AND (@LoaiBan IS NULL OR b.LoaiBan = @LoaiBan);";

        var result = new RevenueSummaryDTO();
        using var conn = DBConnection.GetConnection();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@Start", SqlDbType.DateTime).Value = start;
        cmd.Parameters.Add("@EndEx", SqlDbType.DateTime).Value = endEx;
        cmd.Parameters.Add("@PrevStart", SqlDbType.DateTime).Value = prevStart;
        cmd.Parameters.Add("@PrevEndEx", SqlDbType.DateTime).Value = prevEndEx;
        cmd.Parameters.Add("@LoaiBan", SqlDbType.NVarChar, 30).Value = (object?)tableType ?? DBNull.Value;

        conn.Open();
        using var reader = cmd.ExecuteReader();
        if (reader.Read())
        {
            result.TongDoanhThu = reader.GetDecimal(0);
            result.TongTienGioChoi = reader.GetDecimal(1);
            result.TongTienDichVu = reader.GetDecimal(2);
            result.TongGiamGia = reader.GetDecimal(3);
            result.SoLuotKhach = reader.GetInt32(4);
        }

        if (reader.NextResult() && reader.Read())
        {
            result.DoanhThuKyTruoc = reader.GetDecimal(0);
        }

        return result;
    }

    public List<DailyRevenueDTO> GetDailyRevenue(DateTime fromDate, DateTime toDate, string? loaiBan = null)
    {
        DateTime start = NormalizeStart(fromDate);
        DateTime endEx = NormalizeEndExclusive(toDate);
        string? tableType = NormalizeLoaiBan(loaiBan);

        const string sql = @"
            SELECT
                CAST(hd.GioKetThuc AS DATE) AS Ngay,
                COUNT(*) AS SoHoaDon,
                ISNULL(SUM(hd.TienGioChoi), 0) AS TienGioChoi,
                ISNULL(SUM(hd.TienDichVu), 0) AS TienDichVu,
                ISNULL(SUM(hd.GiamGia), 0) AS GiamGia,
                ISNULL(SUM(hd.TienGioChoi + hd.TienDichVu - hd.GiamGia), 0) AS TongDoanhThu
            FROM HoaDon hd
            INNER JOIN BanBida b ON hd.MaBan = b.MaBan
            WHERE hd.TrangThai = 1
              AND hd.GioKetThuc >= @Start AND hd.GioKetThuc < @EndEx
              AND (@LoaiBan IS NULL OR b.LoaiBan = @LoaiBan)
            GROUP BY CAST(hd.GioKetThuc AS DATE)
            ORDER BY Ngay";

        var list = new List<DailyRevenueDTO>();
        using var conn = DBConnection.GetConnection();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@Start", SqlDbType.DateTime).Value = start;
        cmd.Parameters.Add("@EndEx", SqlDbType.DateTime).Value = endEx;
        cmd.Parameters.Add("@LoaiBan", SqlDbType.NVarChar, 30).Value = (object?)tableType ?? DBNull.Value;

        conn.Open();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new DailyRevenueDTO
            {
                Ngay = reader.GetDateTime(0),
                SoHoaDon = reader.GetInt32(1),
                TienGioChoi = reader.GetDecimal(2),
                TienDichVu = reader.GetDecimal(3),
                GiamGia = reader.GetDecimal(4),
                TongDoanhThu = reader.GetDecimal(5)
            });
        }

        return list;
    }

    public List<TableTypeRevenueDTO> GetRevenueByTableType(DateTime fromDate, DateTime toDate)
    {
        DateTime start = NormalizeStart(fromDate);
        DateTime endEx = NormalizeEndExclusive(toDate);

        const string sql = @"
            SELECT
                b.LoaiBan,
                COUNT(DISTINCT b.MaBan) AS SoBan,
                ISNULL(SUM(CASE WHEN hd.TrangThai = 1 AND hd.GioKetThuc >= @Start AND hd.GioKetThuc < @EndEx
                                THEN hd.TienGioChoi + hd.TienDichVu - hd.GiamGia ELSE 0 END), 0) AS TongDoanhThu
            FROM BanBida b
            LEFT JOIN HoaDon hd ON b.MaBan = hd.MaBan
            GROUP BY b.LoaiBan
            ORDER BY TongDoanhThu DESC";

        var list = new List<TableTypeRevenueDTO>();
        using var conn = DBConnection.GetConnection();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@Start", SqlDbType.DateTime).Value = start;
        cmd.Parameters.Add("@EndEx", SqlDbType.DateTime).Value = endEx;

        conn.Open();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new TableTypeRevenueDTO
            {
                LoaiBan = reader.GetString(0),
                SoBan = reader.GetInt32(1),
                TongDoanhThu = reader.GetDecimal(2)
            });
        }

        return list;
    }

    public List<TableUtilizationDTO> GetTableUtilization(DateTime fromDate, DateTime toDate, string? loaiBan = null)
    {
        DateTime start = NormalizeStart(fromDate);
        DateTime endEx = NormalizeEndExclusive(toDate);
        string? tableType = NormalizeLoaiBan(loaiBan);

        const string sql = @"
            SELECT
                b.MaBan,
                b.TenBan,
                b.LoaiBan,
                COUNT(hd.MaHD) AS SoLuotMo,
                CAST(ISNULL(SUM(DATEDIFF(MINUTE, hd.GioBatDau, hd.GioKetThuc)) / 60.0, 0) AS DECIMAL(10,2)) AS TongGioChoi,
                ISNULL(SUM(hd.TienGioChoi), 0) AS DoanhThuGio,
                ISNULL(SUM(hd.TienDichVu), 0) AS DoanhThuDichVu,
                ISNULL(SUM(hd.TienGioChoi + hd.TienDichVu - hd.GiamGia), 0) AS TongCong
            FROM BanBida b
            LEFT JOIN HoaDon hd ON b.MaBan = hd.MaBan
                AND hd.TrangThai = 1
                AND hd.GioKetThuc >= @Start AND hd.GioKetThuc < @EndEx
            WHERE (@LoaiBan IS NULL OR b.LoaiBan = @LoaiBan)
            GROUP BY b.MaBan, b.TenBan, b.LoaiBan
            ORDER BY TongCong DESC, b.MaBan";

        var list = new List<TableUtilizationDTO>();
        using var conn = DBConnection.GetConnection();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@Start", SqlDbType.DateTime).Value = start;
        cmd.Parameters.Add("@EndEx", SqlDbType.DateTime).Value = endEx;
        cmd.Parameters.Add("@LoaiBan", SqlDbType.NVarChar, 30).Value = (object?)tableType ?? DBNull.Value;

        conn.Open();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new TableUtilizationDTO
            {
                MaBan = reader.GetInt32(0),
                TenBan = reader.GetString(1),
                LoaiBan = reader.GetString(2),
                SoLuotMo = reader.GetInt32(3),
                TongGioChoi = reader.GetDecimal(4),
                DoanhThuGio = reader.GetDecimal(5),
                DoanhThuDichVu = reader.GetDecimal(6),
                TongCong = reader.GetDecimal(7)
            });
        }

        return list;
    }

    public List<GoldenHourDTO> GetGoldenHours(DateTime fromDate, DateTime toDate, string? loaiBan = null)
    {
        DateTime start = NormalizeStart(fromDate);
        DateTime endEx = NormalizeEndExclusive(toDate);
        string? tableType = NormalizeLoaiBan(loaiBan);

        const string sql = @"
            SELECT
                CASE
                    WHEN DATEPART(HOUR, hd.GioBatDau) >= 8 AND DATEPART(HOUR, hd.GioBatDau) < 12 THEN N'Sáng (08h-12h)'
                    WHEN DATEPART(HOUR, hd.GioBatDau) >= 12 AND DATEPART(HOUR, hd.GioBatDau) < 18 THEN N'Chiều (12h-18h)'
                    WHEN DATEPART(HOUR, hd.GioBatDau) >= 18 AND DATEPART(HOUR, hd.GioBatDau) <= 23 THEN N'Tối (18h-24h)'
                    ELSE N'Đêm (00h-08h)'
                END AS KhungGio,
                COUNT(*) AS SoLuotMo
            FROM HoaDon hd
            INNER JOIN BanBida b ON hd.MaBan = b.MaBan
            WHERE hd.GioBatDau >= @Start AND hd.GioBatDau < @EndEx
              AND (@LoaiBan IS NULL OR b.LoaiBan = @LoaiBan)
            GROUP BY
                CASE
                    WHEN DATEPART(HOUR, hd.GioBatDau) >= 8 AND DATEPART(HOUR, hd.GioBatDau) < 12 THEN N'Sáng (08h-12h)'
                    WHEN DATEPART(HOUR, hd.GioBatDau) >= 12 AND DATEPART(HOUR, hd.GioBatDau) < 18 THEN N'Chiều (12h-18h)'
                    WHEN DATEPART(HOUR, hd.GioBatDau) >= 18 AND DATEPART(HOUR, hd.GioBatDau) <= 23 THEN N'Tối (18h-24h)'
                    ELSE N'Đêm (00h-08h)'
                END";

        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["Sáng (08h-12h)"] = 0,
            ["Chiều (12h-18h)"] = 0,
            ["Tối (18h-24h)"] = 0
        };

        using var conn = DBConnection.GetConnection();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@Start", SqlDbType.DateTime).Value = start;
        cmd.Parameters.Add("@EndEx", SqlDbType.DateTime).Value = endEx;
        cmd.Parameters.Add("@LoaiBan", SqlDbType.NVarChar, 30).Value = (object?)tableType ?? DBNull.Value;

        conn.Open();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            string slot = reader.GetString(0);
            int qty = reader.GetInt32(1);
            counts[slot] = qty;
        }

        var result = new List<GoldenHourDTO>
        {
            new() { KhungGio = "Sáng (08h-12h)", SoLuotMo = counts["Sáng (08h-12h)"], ThuTu = 1 },
            new() { KhungGio = "Chiều (12h-18h)", SoLuotMo = counts["Chiều (12h-18h)"], ThuTu = 2 },
            new() { KhungGio = "Tối (18h-24h)", SoLuotMo = counts["Tối (18h-24h)"], ThuTu = 3 }
        };

        if (counts.TryGetValue("Đêm (00h-08h)", out int nightCount) && nightCount > 0)
        {
            result.Add(new GoldenHourDTO { KhungGio = "Đêm (00h-08h)", SoLuotMo = nightCount, ThuTu = 4 });
        }

        return result;
    }

    public List<TopServiceDTO> GetTopSellingServices(DateTime fromDate, DateTime toDate, int topN = 5)
    {
        DateTime start = NormalizeStart(fromDate);
        DateTime endEx = NormalizeEndExclusive(toDate);

        const string sql = @"
            SELECT TOP (@TopN)
                dv.MaDV,
                dv.TenDV,
                dv.LoaiDV,
                SUM(ct.SoLuong) AS TongSoLuong,
                SUM(ct.SoLuong * ct.DonGia) AS TongDoanhThu
            FROM ChiTietHoaDon ct
            INNER JOIN HoaDon hd ON ct.MaHD = hd.MaHD
            INNER JOIN MenuDichVu dv ON ct.MaDV = dv.MaDV
            WHERE hd.TrangThai = 1
              AND hd.GioKetThuc >= @Start AND hd.GioKetThuc < @EndEx
            GROUP BY dv.MaDV, dv.TenDV, dv.LoaiDV
            ORDER BY TongSoLuong DESC, TongDoanhThu DESC";

        var list = new List<TopServiceDTO>();
        using var conn = DBConnection.GetConnection();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@TopN", SqlDbType.Int).Value = topN;
        cmd.Parameters.Add("@Start", SqlDbType.DateTime).Value = start;
        cmd.Parameters.Add("@EndEx", SqlDbType.DateTime).Value = endEx;

        conn.Open();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new TopServiceDTO
            {
                MaDV = reader.GetInt32(0),
                TenDV = reader.GetString(1),
                LoaiDV = reader.GetString(2),
                TongSoLuong = reader.GetInt32(3),
                TongDoanhThu = reader.GetDecimal(4)
            });
        }

        return list;
    }

    public List<LowStockItemDTO> GetLowStockItems(int threshold = 10)
    {
        const string sql = @"
            SELECT MaDV, TenDV, LoaiDV, DonGia, TonKho
            FROM MenuDichVu
            WHERE LoaiDV IN (N'Đồ ăn', N'Đồ uống') AND TonKho <= @Threshold
            ORDER BY TonKho ASC, TenDV";

        var list = new List<LowStockItemDTO>();
        using var conn = DBConnection.GetConnection();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@Threshold", SqlDbType.Int).Value = threshold;

        conn.Open();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new LowStockItemDTO
            {
                MaDV = reader.GetInt32(0),
                TenDV = reader.GetString(1),
                LoaiDV = reader.GetString(2),
                DonGia = reader.GetDecimal(3),
                TonKho = reader.GetInt32(4),
                DinhMucToiThieu = threshold
            });
        }

        return list;
    }
}
