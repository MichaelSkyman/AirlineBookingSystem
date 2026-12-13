using AirlineBooking.Common.DTOs;

namespace AirlineBooking.DAL.KhaiThacBay;

public enum TrangThaiSuaXoaChuyenBay
{
    KhongTonTai = 0,
    DaXoa = 1,
    DaPhatSinhGiaoDich = 2,
    ChoPhep = 3,
}

public interface IChuyenBayRepository
{
    Task<IReadOnlyList<TomTatChuyenBayDto>> DanhSachAsync(CancellationToken ct = default);

    Task<ChiTietChuyenBayDto?> LayChiTietAsync(string maChuyenBay, CancellationToken ct = default);

    Task<IReadOnlyList<SanBayDto>> LaySanBayHoatDongAsync(bool khoaDoc = false, CancellationToken ct = default);

    Task<IReadOnlyList<HangVeDto>> LayHangVeHoatDongAsync(bool khoaDoc = false, CancellationToken ct = default);

    Task<bool> TonTaiMaAsync(string maChuyenBay, bool khoa = false, CancellationToken ct = default);

    Task<TrangThaiSuaXoaChuyenBay> KhoaVaKiemTraSuaXoaAsync(string maChuyenBay, CancellationToken ct = default);

    Task ThemAsync(
        ChuyenBayDto chuyenBay,
        IReadOnlyList<ChiTietHangVeChuyenBayDto> hangVe,
        IReadOnlyList<ChiTietSanBayTrungGianDto> trungGian,
        CancellationToken ct = default);

    Task CapNhatAsync(
        ChuyenBayDto chuyenBay,
        IReadOnlyList<ChiTietHangVeChuyenBayDto> hangVe,
        IReadOnlyList<ChiTietSanBayTrungGianDto> trungGian,
        CancellationToken ct = default);

    Task XoaMemAsync(string maChuyenBay, CancellationToken ct = default);
}
