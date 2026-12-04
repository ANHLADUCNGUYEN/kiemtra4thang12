namespace BilliardsClub.DTO;

/// <summary>
/// Đại diện cho một hóa đơn tính tiền trong bảng HoaDon.
/// </summary>
public class HoaDonDTO
{
    public int MaHD { get; set; }
    public int MaBan { get; set; }
    public DateTime GioBatDau { get; set; }
    public DateTime? GioKetThuc { get; set; }
    public decimal TienGioChoi { get; set; }
    public decimal TienDichVu { get; set; }
    public decimal GiamGia { get; set; }
    public bool TrangThai { get; set; } // false (0): Chưa thanh toán, true (1): Đã thanh toán
}
