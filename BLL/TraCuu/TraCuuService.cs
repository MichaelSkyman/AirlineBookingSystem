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
        var soNgayDat = await repository.LaySoNgayDatVeTruocAsync(ct);
        return new BoLocTraCuu(sanBays, hangVes, soNgayDat);
    }

    public async Task<ChiTietTraCuuDto> LayChiTietAsync(string maChuyenBay, CancellationToken ct = default)
    {
        var ma = maChuyenBay?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(ma) || ma.Length is < 3 or > 10 || !ma.All(char.IsAsciiLetterOrDigit))
            throw new DuLieuKhongHopLeException("Mã chuyến bay không hợp lệ.", tenTruong: "MaChuyenBay");

        return await repository.LayChiTietAsync(ma, ct)
            ?? throw new KhongTimThayException("Không tìm thấy chuyến bay.");
    }

    public Task<KetQuaPhanTrang<KetQuaTraCuuChuyenBay>> TraCuuChuyenBayAsync(
        DieuKienTraCuuChuyenBay dieuKien,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(dieuKien);

        var maSanBayDi = string.IsNullOrWhiteSpace(dieuKien.MaSanBayDi) ? null : dieuKien.MaSanBayDi.Trim().ToUpperInvariant();
        var maSanBayDen = string.IsNullOrWhiteSpace(dieuKien.MaSanBayDen) ? null : dieuKien.MaSanBayDen.Trim().ToUpperInvariant();
        var maChuyenBay = string.IsNullOrWhiteSpace(dieuKien.MaChuyenBay) ? null : dieuKien.MaChuyenBay.Trim().ToUpperInvariant();
        if (maChuyenBay is not null && (maChuyenBay.Length is < 3 or > 10 || !maChuyenBay.All(char.IsAsciiLetterOrDigit)))
            throw new DuLieuKhongHopLeException("Mã chuyến bay phải gồm 3–10 chữ cái hoặc chữ số.", "BR-4.2", "MaChuyenBay");

        if (maSanBayDi is not null && maSanBayDen is not null &&
            string.Equals(maSanBayDi, maSanBayDen, StringComparison.OrdinalIgnoreCase))
        {
            throw new DuLieuKhongHopLeException(
                "Sân bay đi và sân bay đến không được trùng nhau.",
                "BR-4.2",
                "MaSanBayDen");
        }

        var tuNgay = dieuKien.TuNgay?.Date;
        var denNgay = dieuKien.DenNgay?.Date;

        if (tuNgay is not null && denNgay is not null && tuNgay > denNgay)
        {
            throw new DuLieuKhongHopLeException(
                "Từ ngày không được lớn hơn đến ngày.",
                "BR-4.2", "TuNgay");
        }

        if (tuNgay is not null && denNgay is not null &&
            (tuNgay.Value.Year == 9999 || denNgay > tuNgay.Value.AddYears(1)))
            throw new DuLieuKhongHopLeException("Khoảng tra cứu tối đa một năm.", "BR-4.2", "DenNgay");

        if (denNgay == DateTime.MaxValue.Date)
            throw new DuLieuKhongHopLeException("Đến ngày nằm ngoài phạm vi tra cứu.", "BR-4.2", "DenNgay");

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
            : Math.Min(dieuKien.KichThuocTrang, HangSoChung.TraCuu.SoDongMoiTrang);

        var dieuKienChuan = new DieuKienTraCuuChuyenBay(
            maSanBayDi,
            maSanBayDen,
            tuNgay,
            denNgay,
            maHangVe,
            trang,
            kichThuocTrang,
            maChuyenBay,
            dieuKien.ChiConGhe,
            dieuKien.BaoGomDaKhoiHanh,
            dieuKien.BaoGomDaKhoiHanh ? null : dongHo.BayGio);

        return repository.TraCuuChuyenBayAsync(dieuKienChuan, ct);
    }
}
