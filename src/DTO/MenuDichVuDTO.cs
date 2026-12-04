namespace BilliardsClub.DTO;

/// <summary>
/// Đại diện cho mặt hàng đồ uống, đồ ăn hoặc phụ kiện trong bảng MenuDichVu.
/// </summary>
public class MenuDichVuDTO
{
    public int MaDV { get; set; }
    public string TenDV { get; set; } = string.Empty;
    public string LoaiDV { get; set; } = "Đồ uống";
    public decimal DonGia { get; set; }
    public int TonKho { get; set; }

    public bool CoTruTonKho => !string.Equals(LoaiDV, "Phụ kiện", StringComparison.OrdinalIgnoreCase);

    public override string ToString()
    {
        string stockText = CoTruTonKho ? $"Tồn: {TonKho}" : "Phụ kiện";
        return $"{TenDV} - {DonGia:N0} đ ({stockText})";
    }
}
