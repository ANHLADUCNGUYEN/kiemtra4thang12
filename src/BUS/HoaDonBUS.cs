using System.Data;
using BilliardsClub.DAL;
using BilliardsClub.DTO;

namespace BilliardsClub.BUS;

public class HoaDonBUS
{
    private readonly HoaDonDAL _hoaDonDal = new();
    private readonly BanBidaDAL _banDal = new();
    private readonly MenuDichVuDAL _menuDal = new();

    public HoaDonDTO? GetOpenInvoiceByTable(int maBan) => _hoaDonDal.GetOpenInvoiceByTable(maBan);

    public int OpenTable(int maBan)
    {
        var table = _banDal.GetTableById(maBan)
            ?? throw new InvalidOperationException("Không tìm thấy thông tin bàn.");

        if (table.TrangThai == "Bảo trì")
        {
            throw new InvalidOperationException($"Bàn '{table.TenBan}' đang bảo trì, không thể mở bàn.");
        }

        if (table.TrangThai != "Trống")
        {
            throw new InvalidOperationException($"Bàn '{table.TenBan}' hiện đang được sử dụng.");
        }

        return _hoaDonDal.OpenTable(maBan);
    }

    public void TransferTable(int maHD, int fromMaBan, int toMaBan)
    {
        if (fromMaBan == toMaBan)
        {
            throw new ArgumentException("Bàn đích phải khác bàn hiện tại.");
        }

        var fromTable = _banDal.GetTableById(fromMaBan)
            ?? throw new InvalidOperationException("Không tìm thấy bàn nguồn.");
        var toTable = _banDal.GetTableById(toMaBan)
            ?? throw new InvalidOperationException("Không tìm thấy bàn đích.");

        if (fromTable.TrangThai != "Đang chơi")
        {
            throw new InvalidOperationException("Chỉ có thể chuyển từ bàn đang chơi.");
        }

        if (toTable.TrangThai != "Trống")
        {
            throw new InvalidOperationException($"Bàn đích '{toTable.TenBan}' hiện không trống.");
        }

        _hoaDonDal.TransferTable(maHD, fromMaBan, toMaBan);
    }

    public DataTable GetOrderDetailsDataTable(int maHD) => _hoaDonDal.GetOrderDetailsDataTable(maHD);

    /// <summary>
    /// Thêm hoặc cộng dồn món vào DataTable ngắt kết nối và đồng bộ xuống SQL Server bằng SqlDataAdapter.
    /// </summary>
    public void AddOrderItem(DataTable dt, int maHD, int maDV, int soLuong)
    {
        if (soLuong <= 0)
        {
            throw new ArgumentException("Số lượng gọi thêm phải lớn hơn 0.");
        }

        var menu = _menuDal.GetById(maDV)
            ?? throw new InvalidOperationException("Mặt hàng không còn tồn tại trong thực đơn.");

        DataRow? existingRow = dt.Rows.Find(new object[] { maHD, maDV });
        int currentQty = existingRow != null ? Convert.ToInt32(existingRow["SoLuong"]) : 0;
        int newQty = currentQty + soLuong;

        if (menu.CoTruTonKho && newQty > menu.TonKho)
        {
            throw new InvalidOperationException(
                $"Không đủ tồn kho! '{menu.TenDV}' hiện chỉ còn {menu.TonKho} (đã gọi {currentQty}, muốn thêm {soLuong}).");
        }

        if (existingRow != null)
        {
            existingRow["SoLuong"] = newQty;
        }
        else
        {
            DataRow newRow = dt.NewRow();
            newRow["MaHD"] = maHD;
            newRow["MaDV"] = menu.MaDV;
            newRow["TenDV"] = menu.TenDV;
            newRow["LoaiDV"] = menu.LoaiDV;
            newRow["SoLuong"] = soLuong;
            newRow["DonGia"] = menu.DonGia;
            dt.Rows.Add(newRow);
        }

        _hoaDonDal.SyncOrderDetailsDisconnected(dt);
    }

    /// <summary>
    /// Tăng hoặc giảm số lượng món trên DataTable; nếu <= 0 thì xóa khỏi hóa đơn.
    /// </summary>
    public void AdjustOrderItemQuantity(DataTable dt, int maHD, int maDV, int delta)
    {
        DataRow? row = dt.Rows.Find(new object[] { maHD, maDV });
        if (row == null)
        {
            throw new InvalidOperationException("Không tìm thấy món cần điều chỉnh trong hóa đơn.");
        }

        int currentQty = Convert.ToInt32(row["SoLuong"]);
        int nextQty = currentQty + delta;

        if (nextQty <= 0)
        {
            row.Delete();
        }
        else
        {
            if (delta > 0)
            {
                var menu = _menuDal.GetById(maDV)
                    ?? throw new InvalidOperationException("Không tìm thấy mặt hàng trong thực đơn.");
                if (menu.CoTruTonKho && nextQty > menu.TonKho)
                {
                    throw new InvalidOperationException(
                        $"Không đủ tồn kho! '{menu.TenDV}' chỉ còn tối đa {menu.TonKho}.");
                }
            }

            row["SoLuong"] = nextQty;
        }

        _hoaDonDal.SyncOrderDetailsDisconnected(dt);
    }

    public void RemoveOrderItem(DataTable dt, int maHD, int maDV)
    {
        DataRow? row = dt.Rows.Find(new object[] { maHD, maDV });
        if (row == null)
        {
            return;
        }

        row.Delete();
        _hoaDonDal.SyncOrderDetailsDisconnected(dt);
    }

    public decimal CalculateServiceTotal(DataTable? dt)
    {
        if (dt == null || dt.Rows.Count == 0)
        {
            return 0m;
        }

        decimal sum = 0m;
        foreach (DataRow row in dt.Rows)
        {
            if (row.RowState == DataRowState.Deleted)
            {
                continue;
            }

            sum += Convert.ToDecimal(row["SoLuong"]) * Convert.ToDecimal(row["DonGia"]);
        }

        return sum;
    }

    /// <summary>
    /// Tính tiền giờ chơi theo block 15 phút (tối thiểu 15 phút = 0.25 giờ) hoặc chính xác theo phút.
    /// </summary>
    public (double TongPhut, decimal SoGioTinhTien, decimal TienGioChoi) CalculatePlayFee(
        DateTime gioBatDau,
        DateTime gioKetThuc,
        decimal giaTheoGio,
        bool round15MinuteBlock = true)
    {
        double totalMinutes = Math.Max(0, (gioKetThuc - gioBatDau).TotalMinutes);
        decimal billableHours;

        if (round15MinuteBlock)
        {
            int blocks = Math.Max(1, (int)Math.Ceiling(totalMinutes / 15.0));
            billableHours = blocks * 0.25m;
        }
        else
        {
            decimal mins = Math.Max(1m, (decimal)Math.Ceiling(totalMinutes));
            billableHours = Math.Round(mins / 60m, 4);
        }

        decimal fee = Math.Round(billableHours * giaTheoGio, 0, MidpointRounding.AwayFromZero);
        return (totalMinutes, billableHours, fee);
    }

    public void Checkout(int maHD, int maBan, decimal tienGioChoi, decimal tienDichVu, decimal giamGia)
    {
        if (tienGioChoi < 0 || tienDichVu < 0 || giamGia < 0)
        {
            throw new ArgumentException("Số tiền và giảm giá không được âm.");
        }

        if (giamGia > tienGioChoi + tienDichVu)
        {
            throw new ArgumentException("Tiền giảm giá không được vượt quá tổng tiền giờ và dịch vụ.");
        }

        _hoaDonDal.CheckoutWithTransaction(maHD, maBan, tienGioChoi, tienDichVu, giamGia);
    }
}
