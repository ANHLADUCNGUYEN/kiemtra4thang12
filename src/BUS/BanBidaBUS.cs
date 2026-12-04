using BilliardsClub.DAL;
using BilliardsClub.DTO;

namespace BilliardsClub.BUS;

public class BanBidaBUS
{
    private readonly BanBidaDAL _dal = new();

    public List<BanBidaDTO> GetAllTables() => _dal.GetAllTables();

    public List<BanBidaDTO> GetEmptyTables() => _dal.GetEmptyTables();

    public BanBidaDTO? GetTableById(int maBan) => _dal.GetTableById(maBan);

    public void ToggleMaintenance(int maBan, bool enableMaintenance)
    {
        var table = _dal.GetTableById(maBan)
            ?? throw new InvalidOperationException("Không tìm thấy bàn được chọn.");

        if (table.TrangThai == "Đang chơi")
        {
            throw new InvalidOperationException("Không thể chuyển bàn đang có khách sang trạng thái Bảo trì.");
        }

        string nextStatus = enableMaintenance ? "Bảo trì" : "Trống";
        _dal.UpdateTableStatus(maBan, nextStatus);
    }
}
