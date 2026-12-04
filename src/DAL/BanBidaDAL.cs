using System.Data;
using Microsoft.Data.SqlClient;
using BilliardsClub.DTO;

namespace BilliardsClub.DAL;

public class BanBidaDAL
{
    /// <summary>
    /// Lấy toàn bộ danh sách bàn kèm MaHD và GioBatDau của hóa đơn đang mở (nếu có).
    /// </summary>
    public List<BanBidaDTO> GetAllTables()
    {
        var list = new List<BanBidaDTO>();
        const string sql = @"
            SELECT b.MaBan, b.TenBan, b.LoaiBan, b.GiaTheoGio, b.TrangThai,
                   hd.MaHD AS MaHDHienTai, hd.GioBatDau AS GioBatDauHienTai
            FROM BanBida b
            OUTER APPLY (
                SELECT TOP 1 h.MaHD, h.GioBatDau
                FROM HoaDon h
                WHERE h.MaBan = b.MaBan AND h.TrangThai = 0
                ORDER BY h.MaHD DESC
            ) hd
            ORDER BY b.MaBan";

        using var conn = DBConnection.GetConnection();
        using var cmd = new SqlCommand(sql, conn);
        conn.Open();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new BanBidaDTO
            {
                MaBan = reader.GetInt32(reader.GetOrdinal("MaBan")),
                TenBan = reader.GetString(reader.GetOrdinal("TenBan")),
                LoaiBan = reader.GetString(reader.GetOrdinal("LoaiBan")),
                GiaTheoGio = reader.GetDecimal(reader.GetOrdinal("GiaTheoGio")),
                TrangThai = reader.GetString(reader.GetOrdinal("TrangThai")),
                MaHDHienTai = reader.IsDBNull(reader.GetOrdinal("MaHDHienTai"))
                    ? null
                    : reader.GetInt32(reader.GetOrdinal("MaHDHienTai")),
                GioBatDauHienTai = reader.IsDBNull(reader.GetOrdinal("GioBatDauHienTai"))
                    ? null
                    : reader.GetDateTime(reader.GetOrdinal("GioBatDauHienTai"))
            });
        }

        return list;
    }

    public List<BanBidaDTO> GetEmptyTables()
    {
        return GetAllTables().Where(t => t.TrangThai == "Trống").ToList();
    }

    public BanBidaDTO? GetTableById(int maBan)
    {
        return GetAllTables().FirstOrDefault(t => t.MaBan == maBan);
    }

    public bool UpdateTableStatus(int maBan, string trangThai)
    {
        const string sql = "UPDATE BanBida SET TrangThai = @TrangThai WHERE MaBan = @MaBan";
        using var conn = DBConnection.GetConnection();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@TrangThai", SqlDbType.NVarChar, 20).Value = trangThai;
        cmd.Parameters.Add("@MaBan", SqlDbType.Int).Value = maBan;
        conn.Open();
        return cmd.ExecuteNonQuery() > 0;
    }
}
