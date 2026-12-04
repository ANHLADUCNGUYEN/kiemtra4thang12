namespace BilliardsClub.DTO;

/// <summary>
/// Tổng hợp chỉ số KPI báo cáo kinh doanh theo khoảng thời gian.
/// </summary>
public class RevenueSummaryDTO
{
    public decimal TongDoanhThu { get; set; }
    public decimal TongTienGioChoi { get; set; }
    public decimal TongTienDichVu { get; set; }
    public decimal TongGiamGia { get; set; }
    public int SoLuotKhach { get; set; }
    public decimal DoanhThuKyTruoc { get; set; }

    private decimal TongTruocGiam => TongTienGioChoi + TongTienDichVu;
    public decimal TyLeTienGio => TongTruocGiam > 0 ? Math.Round(TongTienGioChoi * 100m / TongTruocGiam, 1) : 0m;
    public decimal TyLeDichVu => TongTruocGiam > 0 ? Math.Round(100m - TyLeTienGio, 1) : 0m;
    public decimal TrungBinhMoiHoaDon => SoLuotKhach > 0 ? Math.Round(TongDoanhThu / SoLuotKhach, 0) : 0m;
}

/// <summary>
/// Doanh thu chi tiết theo từng ngày.
/// </summary>
public class DailyRevenueDTO
{
    public DateTime Ngay { get; set; }
    public int SoHoaDon { get; set; }
    public decimal TienGioChoi { get; set; }
    public decimal TienDichVu { get; set; }
    public decimal GiamGia { get; set; }
    public decimal TongDoanhThu { get; set; }
}

/// <summary>
/// Tỷ trọng doanh thu theo loại bàn.
/// </summary>
public class TableTypeRevenueDTO
{
    public string LoaiBan { get; set; } = string.Empty;
    public int SoBan { get; set; }
    public decimal TongDoanhThu { get; set; }
}

/// <summary>
/// Hiệu suất khai thác từng bàn Bida.
/// </summary>
public class TableUtilizationDTO
{
    public int MaBan { get; set; }
    public string TenBan { get; set; } = string.Empty;
    public string LoaiBan { get; set; } = string.Empty;
    public int SoLuotMo { get; set; }
    public decimal TongGioChoi { get; set; }
    public decimal DoanhThuGio { get; set; }
    public decimal DoanhThuDichVu { get; set; }
    public decimal TongCong { get; set; }
}

/// <summary>
/// Phân bố lượt mở bàn theo khung giờ trong ngày.
/// </summary>
public class GoldenHourDTO
{
    public string KhungGio { get; set; } = string.Empty;
    public int SoLuotMo { get; set; }
    public int ThuTu { get; set; }
}

/// <summary>
/// Top dịch vụ bán chạy nhất.
/// </summary>
public class TopServiceDTO
{
    public int MaDV { get; set; }
    public string TenDV { get; set; } = string.Empty;
    public string LoaiDV { get; set; } = string.Empty;
    public int TongSoLuong { get; set; }
    public decimal TongDoanhThu { get; set; }
}

/// <summary>
/// Mặt hàng cảnh báo tồn kho thấp.
/// </summary>
public class LowStockItemDTO
{
    public int MaDV { get; set; }
    public string TenDV { get; set; } = string.Empty;
    public string LoaiDV { get; set; } = string.Empty;
    public decimal DonGia { get; set; }
    public int TonKho { get; set; }
    public int DinhMucToiThieu { get; set; } = 10;
    public string TrangThaiCanhBao =>
        TonKho <= 5 ? "NGUY HIỂM - CẦN NHẬP GẤP" : "SẮP HẾT HÀNG";
}
