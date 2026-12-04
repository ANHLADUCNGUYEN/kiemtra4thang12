using System.Text;
using BilliardsClub.DAL;
using BilliardsClub.DTO;

namespace BilliardsClub.BUS;

public class ThongKeBUS
{
    private readonly ThongKeDAL _dal = new();

    private static void ValidateDateRange(DateTime fromDate, DateTime toDate)
    {
        if (fromDate.Date > toDate.Date)
        {
            throw new ArgumentException("Ngày bắt đầu không được lớn hơn ngày kết thúc.");
        }
    }

    public RevenueSummaryDTO GetRevenueSummary(DateTime fromDate, DateTime toDate, string? loaiBan = null)
    {
        ValidateDateRange(fromDate, toDate);
        return _dal.GetRevenueSummary(fromDate, toDate, loaiBan);
    }

    public List<DailyRevenueDTO> GetDailyRevenue(DateTime fromDate, DateTime toDate, string? loaiBan = null)
    {
        ValidateDateRange(fromDate, toDate);
        return _dal.GetDailyRevenue(fromDate, toDate, loaiBan);
    }

    public List<TableTypeRevenueDTO> GetRevenueByTableType(DateTime fromDate, DateTime toDate)
    {
        ValidateDateRange(fromDate, toDate);
        return _dal.GetRevenueByTableType(fromDate, toDate);
    }

    public List<TableUtilizationDTO> GetTableUtilization(DateTime fromDate, DateTime toDate, string? loaiBan = null)
    {
        ValidateDateRange(fromDate, toDate);
        return _dal.GetTableUtilization(fromDate, toDate, loaiBan);
    }

    public List<GoldenHourDTO> GetGoldenHours(DateTime fromDate, DateTime toDate, string? loaiBan = null)
    {
        ValidateDateRange(fromDate, toDate);
        return _dal.GetGoldenHours(fromDate, toDate, loaiBan);
    }

    public List<TopServiceDTO> GetTopSellingServices(DateTime fromDate, DateTime toDate, int topN = 5)
    {
        ValidateDateRange(fromDate, toDate);
        return _dal.GetTopSellingServices(fromDate, toDate, topN);
    }

    public List<LowStockItemDTO> GetLowStockItems(int threshold = 10)
    {
        return _dal.GetLowStockItems(threshold);
    }

    public void ExportRevenueReportCsv(
        string filePath,
        DateTime fromDate,
        DateTime toDate,
        RevenueSummaryDTO summary,
        List<DailyRevenueDTO> dailyList,
        List<TableUtilizationDTO> tableList)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"BAO CAO DOANH THU BILLIARDS CLUB ({fromDate:dd/MM/yyyy} - {toDate:dd/MM/yyyy})");
        sb.AppendLine($"Tong doanh thu,{summary.TongDoanhThu}");
        sb.AppendLine($"Doanh thu tien gio,{summary.TongTienGioChoi}");
        sb.AppendLine($"Doanh thu dich vu,{summary.TongTienDichVu}");
        sb.AppendLine($"Tong giam gia,{summary.TongGiamGia}");
        sb.AppendLine($"So luot khach (Hoa don),{summary.SoLuotKhach}");
        sb.AppendLine();

        sb.AppendLine("DOANH THU THEO NGAY");
        sb.AppendLine("Ngay,So hoa don,Tien gio choi,Tien dich vu,Giam gia,Tong doanh thu");
        foreach (var d in dailyList)
        {
            sb.AppendLine($"{d.Ngay:dd/MM/yyyy},{d.SoHoaDon},{d.TienGioChoi},{d.TienDichVu},{d.GiamGia},{d.TongDoanhThu}");
        }

        sb.AppendLine();
        sb.AppendLine("HIEU SUAT KHAI THAC TUNG BAN");
        sb.AppendLine("MaBan,TenBan,LoaiBan,SoLuotMo,TongGioChoi,DoanhThuGio,DoanhThuDichVu,TongCong");
        foreach (var t in tableList)
        {
            sb.AppendLine($"{t.MaBan},\"{t.TenBan}\",\"{t.LoaiBan}\",{t.SoLuotMo},{t.TongGioChoi},{t.DoanhThuGio},{t.DoanhThuDichVu},{t.TongCong}");
        }

        File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(true));
    }

    public void ExportLowStockCsv(string filePath, List<LowStockItemDTO> items)
    {
        var sb = new StringBuilder();
        sb.AppendLine("PHIEU CANH BAO TON KHO & DE XUAT NHAP HANG");
        sb.AppendLine($"Ngay xuat,{DateTime.Now:dd/MM/yyyy HH:mm}");
        sb.AppendLine("MaDV,TenDV,LoaiDV,DonGiaBan,TonKhoHienTai,DinhMucToiThieu,DeXuatNhapThem,TrangThai");
        foreach (var item in items)
        {
            int suggestImport = Math.Max(10, item.DinhMucToiThieu * 2 - item.TonKho);
            sb.AppendLine($"{item.MaDV},\"{item.TenDV}\",\"{item.LoaiDV}\",{item.DonGia},{item.TonKho},{item.DinhMucToiThieu},{suggestImport},\"{item.TrangThaiCanhBao}\"");
        }

        File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(true));
    }
}
