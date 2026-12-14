using AirlineBooking.Common.DTOs;

namespace AirlineBooking.DAL.QuyDinh;

public interface IQuyDinhRepository
{
    Task<IReadOnlyList<ThamSoDto>> LayTatCaThamSoAsync(bool khoaCapNhat = false, CancellationToken ct = default);

    Task<bool> CapNhatThamSoAsync(string tenThamSo, int giaTriMoi, byte[] rowVersionCu, CancellationToken ct = default);

    Task<IReadOnlyList<SanBayQuanLyDto>> LayDanhSachSanBayAsync(bool khoa = false, CancellationToken ct = default);

    Task<SanBayQuanLyDto?> KhoaSanBayAsync(string maSanBay, CancellationToken ct = default);

    Task ThemSanBayAsync(SanBayDto sanBay, CancellationToken ct = default);

    Task CapNhatSanBayAsync(SanBayDto sanBay, CancellationToken ct = default);

    Task XoaSanBayAsync(string maSanBay, CancellationToken ct = default);

    Task<IReadOnlyList<HangVeQuanLyDto>> LayDanhSachHangVeAsync(bool khoa = false, CancellationToken ct = default);

    Task<HangVeQuanLyDto?> KhoaHangVeAsync(string maHangVe, CancellationToken ct = default);

    Task ThemHangVeAsync(HangVeDto hangVe, CancellationToken ct = default);

    Task CapNhatHangVeAsync(HangVeDto hangVe, CancellationToken ct = default);

    Task XoaHangVeAsync(string maHangVe, CancellationToken ct = default);
}
