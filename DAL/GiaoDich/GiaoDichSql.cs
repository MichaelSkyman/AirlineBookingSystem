using System.Data;
using AirlineBooking.DAL.Data;
using Microsoft.Data.SqlClient;

namespace AirlineBooking.DAL.GiaoDich;

internal static class GiaoDichSql
{
    internal static void YeuCauGiaoDich(this IDbSession session)
    {
        if (!session.InTransaction)
        {
            throw new InvalidOperationException("Thao tác cần một giao dịch đang mở.");
        }
    }

    internal static void GanDuLieu(this SqlCommand cmd, DuLieuChungTu duLieu)
    {
        cmd.Parameters.Add("@MaChuyenBay", SqlDbType.VarChar, 10).Value = duLieu.MaChuyenBay;
        cmd.Parameters.Add("@MaHangVe", SqlDbType.VarChar, 10).Value = duLieu.MaHangVe;
        cmd.Parameters.Add("@HoTen", SqlDbType.NVarChar, 100).Value = duLieu.HanhKhach.HoTenHanhKhach;
        cmd.Parameters.Add("@CMND", SqlDbType.VarChar, 12).Value = duLieu.HanhKhach.CMND;
        cmd.Parameters.Add("@DienThoai", SqlDbType.VarChar, 10).Value = duLieu.HanhKhach.DienThoai;
        cmd.Parameters.Add("@GiaTien", SqlDbType.Decimal).Value = duLieu.GiaTien;
        cmd.Parameters.Add("@MaNguoiDung", SqlDbType.Int).Value = duLieu.MaNguoiDung;
    }
}
