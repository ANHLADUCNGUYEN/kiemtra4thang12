namespace BilliardsClub.DTO;

/// <summary>
/// Đại diện cho thông tin một bàn Bida trong bảng BanBida.
/// </summary>
public class BanBidaDTO
{
    public int MaBan { get; set; }
    public string TenBan { get; set; } = string.Empty;
    public string LoaiBan { get; set; } = string.Empty;
    public decimal GiaTheoGio { get; set; }
    public string TrangThai { get; set; } = "Trống";

    /// <summary>
    /// Giờ bắt đầu của hóa đơn đang mở (nếu bàn đang chơi), dùng để hiển thị Timer trên lưới bàn.
    /// </summary>
    public DateTime? GioBatDauHienTai { get; set; }

    /// <summary>
    /// Mã hóa đơn đang mở (nếu có).
    /// </summary>
    public int? MaHDHienTai { get; set; }
}
