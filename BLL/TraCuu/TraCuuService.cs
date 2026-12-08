using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.HangSo;
using AirlineBooking.Common.Loi;
using AirlineBooking.Common.ThoiGian;
using AirlineBooking.DAL.TraCuu;

namespace AirlineBooking.BLL.TraCuu;

public sealed class TraCuuService(ITraCuuRepository repository, IDongHo dongHo) : ITraCuuService
{
    public async Task<BoLocTraCuu> LayBoLocAsync(CancellationToken ct = default)
    {
        var sanBays = await repository.LayDanhSachSanBayHoatDongAsync(ct);
        var hangVes = await repository.LayDanhSachHangVeHoatDongAsync(ct);
        return new BoLocTraCuu(sanBays, hangVes);
    }

    public Task<KetQuaPhanTrang<KetQuaTraCuuChuyenBay>> TraCuuChuyenBayAsync(
        DieuKienTraCuuChuyenBay dieuKien,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(dieuKien);

        var maSanBayDi = string.IsNullOrWhiteSpace(dieuKien.MaSanBayDi) ? null : dieuKien.MaSanBayDi.Trim().ToUpperInvariant();
        var maSanBayDen = string.IsNullOrWhiteSpace(dieuKien.MaSanBayDen) ? null : dieuKien.MaSanBayDen.Trim().ToUpperInvariant();

        if (maSanBayDi is not null && maSanBayDen is not null &&
            string.Equals(maSanBayDi, maSanBayDen, StringComparison.OrdinalIgnoreCase))
        {
            throw new DuLieuKhongHopLeException(
                "Sân bay đi và sân bay đến không được trùng nhau.",
                "BR-1.1",
                "MaSanBayDen");
        }

        var tuNgay = dieuKien.TuNgay?.Date;
        var denNgay = dieuKien.DenNgay?.Date;

        if (tuNgay is not null && denNgay is not null && tuNgay > denNgay)
        {
            throw new DuLieuKhongHopLeException(
                "Từ ngày không được lớn hơn đến ngày.",
                tenTruong: "TuNgay");
        }

        // Mặc định tra cứu trong 30 ngày kể từ hôm nay (giờ Việt Nam UTC+7) khi người dùng không chọn khoảng ngày.
        if (tuNgay is null && denNgay is null)
        {
            var homNay = dongHo.HomNay;
            tuNgay = homNay.ToDateTime(TimeOnly.MinValue);
            denNgay = homNay.AddDays(HangSoChung.TraCuu.SoNgayMacDinh).ToDateTime(TimeOnly.MinValue);
        }

        var maHangVe = string.IsNullOrWhiteSpace(dieuKien.MaHangVe) ? null : dieuKien.MaHangVe.Trim().ToUpperInvariant();
        var trang = Math.Max(1, dieuKien.Trang);
        var kichThuocTrang = dieuKien.KichThuocTrang <= 0
            ? HangSoChung.TraCuu.SoDongMoiTrang
            : dieuKien.KichThuocTrang;

        var dieuKienChuan = new DieuKienTraCuuChuyenBay(
            maSanBayDi,
            maSanBayDen,
            tuNgay,
            denNgay,
            maHangVe,
            trang,
            kichThuocTrang);

        return repository.TraCuuChuyenBayAsync(dieuKienChuan, ct);
    }
}
