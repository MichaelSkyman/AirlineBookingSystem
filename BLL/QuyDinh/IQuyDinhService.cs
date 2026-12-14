using AirlineBooking.Common.DTOs;

namespace AirlineBooking.BLL.QuyDinh;

public interface IQuyDinhService
{
    Task<BangQuyDinhDto> LayBangQuyDinhAsync(CancellationToken ct = default);

    Task<IReadOnlyList<ThayDoiThamSoTomTatDto>> XemTruocThayDoiThamSoAsync(
        IReadOnlyList<ThayDoiThamSoDto> yeuCau, CancellationToken ct = default);

    Task CapNhatThamSoAsync(IReadOnlyList<ThayDoiThamSoDto> yeuCau, CancellationToken ct = default);

    Task<SanBayQuanLyDto> LaySanBayAsync(string maSanBay, CancellationToken ct = default);

    Task ThemSanBayAsync(YeuCauSanBayDto yeuCau, CancellationToken ct = default);

    Task SuaSanBayAsync(YeuCauSanBayDto yeuCau, CancellationToken ct = default);

    Task DatTrangThaiSanBayAsync(string maSanBay, bool hoatDong, bool? trangThaiCu = null, CancellationToken ct = default);

    Task XoaSanBayAsync(string maSanBay, CancellationToken ct = default);

    Task<HangVeQuanLyDto> LayHangVeAsync(string maHangVe, CancellationToken ct = default);

    Task ThemHangVeAsync(YeuCauHangVeDto yeuCau, CancellationToken ct = default);

    Task SuaHangVeAsync(YeuCauHangVeDto yeuCau, CancellationToken ct = default);

    Task DatTrangThaiHangVeAsync(string maHangVe, bool hoatDong, bool? trangThaiCu = null, CancellationToken ct = default);

    Task XoaHangVeAsync(string maHangVe, CancellationToken ct = default);
}
