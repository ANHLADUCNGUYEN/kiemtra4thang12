namespace BilliardsClub.DTO;

/// <summary>
/// Đại diện cho chi tiết dịch vụ gọi thêm trong bảng ChiTietHoaDon.
/// </summary>
public class ChiTietHoaDonDTO
{
    public int MaHD { get; set; }
    public int MaDV { get; set; }
    public string TenDV { get; set; } = string.Empty;
    public string LoaiDV { get; set; } = string.Empty;
    public int SoLuong { get; set; }
    public decimal DonGia { get; set; }
    public decimal ThanhTien => SoLuong * DonGia;
}
