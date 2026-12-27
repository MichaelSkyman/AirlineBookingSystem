using AirlineBooking.BLL.HeThong;
using AirlineBooking.BLL.TraCuu;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.HangSo;
using AirlineBooking.Common.Loi;
using AirlineBooking.DAL.GiaoDich;

namespace AirlineBooking.BLL.GiaoDich;

public sealed record LocChuyen(string? Di, string? Den, DateTime? Ngay, string? MaChuyenTim, int Trang);

public interface ITimChuyenService
{
    Task<IReadOnlyList<SanBayDto>> SanBayAsync(CancellationToken ct);
    Task<KetQuaPhanTrang<ChuyenTimDuoc>> TimAsync(LocChuyen loc, IReadOnlyList<SanBayDto> sanBay,
        DateTime luc, CancellationToken ct);
}

public sealed class TimChuyenService(ITraCuuService traCuu, ITraChuyenRepository kho, IAuthContext auth)
    : ITimChuyenService
{
    public async Task<IReadOnlyList<SanBayDto>> SanBayAsync(CancellationToken ct)
    {
        QuyTacGiaoDich.YeuCauQuyen(auth);
        return await traCuu.LaySanBayAsync(ct);
    }

    public async Task<KetQuaPhanTrang<ChuyenTimDuoc>> TimAsync(LocChuyen loc, IReadOnlyList<SanBayDto> sanBay,
        DateTime luc, CancellationToken ct)
    {
        QuyTacGiaoDich.YeuCauQuyen(auth);
        const int size = HangSoChung.TraCuu.SoDongMoiTrang;
        if (loc.Trang < 1 || loc.Trang > int.MaxValue / size)
            throw new DuLieuKhongHopLeException("Số trang không hợp lệ.");
        if (loc.Ngay?.Date == DateTime.MaxValue.Date)
            throw new DuLieuKhongHopLeException("Ngày khởi hành vượt giới hạn tra cứu.");

        string? SanBay(string? ma)
        {
            if (string.IsNullOrWhiteSpace(ma)) return null;
            var chon = sanBay.FirstOrDefault(s => s.TrangThai &&
                string.Equals(s.MaSanBay, ma.Trim(), StringComparison.OrdinalIgnoreCase));
            return chon?.MaSanBay ?? throw new DuLieuKhongHopLeException("Vui lòng chọn sân bay đang hoạt động.");
        }

        var di = SanBay(loc.Di);
        var den = SanBay(loc.Den);
        var ngay = loc.Ngay?.Date;
        if (!string.IsNullOrWhiteSpace(loc.MaChuyenTim))
        {
            if (di is not null && di == den)
                throw new DuLieuKhongHopLeException("Sân bay đi và sân bay đến không được trùng nhau.");
            var ma = loc.MaChuyenTim.Trim();
            QuyTacGiaoDich.KiemTraMaChuyen(ma);
            var dong = await kho.TimDungMaAsync(ma.ToUpperInvariant(), ct);
            if (dong is null || (di != null && dong.Chuyen.MaSanBayDi != di)
                || (den != null && dong.Chuyen.MaSanBayDen != den)
                || (ngay != null && dong.Chuyen.NgayGioKhoiHanh.Date != ngay))
                return new([], 0, loc.Trang, size);
            return new(loc.Trang == 1 ? [dong] : [], 1, loc.Trang, size);
        }

        // Dùng một mốc cho cửa sổ BM4 và điều kiện giao dịch, kể cả qua nửa đêm.
        var kq = await traCuu.TraCuuChuyenBayAsync(new(di, den, ngay ?? luc.Date,
            ngay ?? luc.Date.AddDays(HangSoChung.TraCuu.SoNgayMacDinh), Trang: loc.Trang,
            KichThuocTrang: size), ct);
        var ds = kq.DanhSach.Select(c => new ChuyenTimDuoc(new(c.MaChuyenBay, c.MaSanBayDi, c.MaSanBayDen,
            c.NgayGioKhoiHanh, c.ThoiGianBay, c.DonGia, false), c.TenSanBayDi, c.TenSanBayDen)).ToArray();
        return new(ds, kq.TongSoDong, loc.Trang, size);
    }
}
