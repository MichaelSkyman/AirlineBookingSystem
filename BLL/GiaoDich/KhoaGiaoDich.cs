using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Loi;
using AirlineBooking.DAL.GiaoDich;

namespace AirlineBooking.BLL.GiaoDich;

internal static class KhoaGiaoDich
{
    internal static async Task<SucChuaGiaoDich> KhoaCapAsync(
        ISucChuaRepository sucChua, string maChuyenBay, string maHangVe, CancellationToken ct) =>
        await sucChua.KhoaVaDocAsync(maChuyenBay, maHangVe, ct)
        ?? throw new KhongTimThayException("Không tìm thấy chuyến bay hoặc hạng vé trên chuyến.");

    internal static async Task<(SucChuaGiaoDich Cap, PhieuDatChoDto Phieu)> KhoaCapVaPhieuAsync(
        ISucChuaRepository sucChua, IPhieuDatChoRepository phieuRepository, PhieuDatChoDto dinhVi,
        string maPhieuDat, CancellationToken ct)
    {
        // Áp dụng cùng thứ tự khóa cho xuất vé và hủy. Dữ liệu định vị đã đọc ngoài transaction.
        var cap = await KhoaCapAsync(sucChua, dinhVi.MaChuyenBay, dinhVi.MaHangVe, ct);
        var phieu = await phieuRepository.LayDeSuaAsync(maPhieuDat, ct)
            ?? throw new KhongTimThayException("Không tìm thấy phiếu đặt chỗ.");
        if (phieu.MaChuyenBay != dinhVi.MaChuyenBay || phieu.MaHangVe != dinhVi.MaHangVe)
        {
            throw new XungDotException("Chuyến bay hoặc hạng của phiếu đã thay đổi. Vui lòng tải lại phiếu.");
        }

        return (cap, phieu);
    }
}
