using BilliardsClub.DAL;
using BilliardsClub.DTO;

namespace BilliardsClub.BUS;

public class MenuDichVuBUS
{
    private readonly MenuDichVuDAL _dal = new();

    public List<MenuDichVuDTO> GetAllMenu() => _dal.GetAllMenu();

    public MenuDichVuDTO? GetById(int maDV) => _dal.GetById(maDV);

    public int SaveMenuItem(MenuDichVuDTO item)
    {
        if (string.IsNullOrWhiteSpace(item.TenDV))
        {
            throw new ArgumentException("Tên dịch vụ không được để trống.");
        }

        if (item.LoaiDV != "Đồ uống" && item.LoaiDV != "Đồ ăn" && item.LoaiDV != "Phụ kiện")
        {
            throw new ArgumentException("Loại dịch vụ phải là 'Đồ uống', 'Đồ ăn' hoặc 'Phụ kiện'.");
        }

        if (item.DonGia < 0)
        {
            throw new ArgumentException("Đơn giá không được nhỏ hơn 0.");
        }

        if (item.TonKho < 0)
        {
            throw new ArgumentException("Số lượng tồn kho không được âm.");
        }

        if (item.MaDV <= 0)
        {
            return _dal.Insert(item);
        }

        _dal.Update(item);
        return item.MaDV;
    }

    public void DeleteMenuItem(int maDV) => _dal.Delete(maDV);

    public void Restock(int maDV, int addQty)
    {
        if (addQty <= 0)
        {
            throw new ArgumentException("Số lượng nhập thêm phải lớn hơn 0.");
        }

        var item = _dal.GetById(maDV)
            ?? throw new InvalidOperationException("Không tìm thấy mặt hàng cần nhập kho.");

        item.TonKho += addQty;
        _dal.Update(item);
    }
}
