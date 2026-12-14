using AirlineBooking.BLL.HeThong;
using AirlineBooking.BLL.KhaiThacBay;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.HeThong;
using AirlineBooking.Common.Loi;
using AirlineBooking.DAL.Data;
using AirlineBooking.DAL.QuyDinh;

namespace AirlineBooking.BLL.QuyDinh;

public sealed class QuyDinhService(
    IDbSession session,
    IQuyDinhRepository repository,
    IAuthContext auth,
    INhatKyService nhatKy) : IQuyDinhService
{
    private const string ThongBaoXungDot = "Quy định đã được người khác thay đổi.";

    public async Task<BangQuyDinhDto> LayBangQuyDinhAsync(CancellationToken ct = default)
    {
        YeuCauQuanLy();
        var thamSo = await repository.LayTatCaThamSoAsync(khoaCapNhat: false, ct);
        var sanBay = await repository.LayDanhSachSanBayAsync(khoa: false, ct);
        var hangVe = await repository.LayDanhSachHangVeAsync(khoa: false, ct);
        return new BangQuyDinhDto(thamSo, sanBay, hangVe);
    }

    public async Task<IReadOnlyList<ThayDoiThamSoTomTatDto>> XemTruocThayDoiThamSoAsync(
        IReadOnlyList<ThayDoiThamSoDto> yeuCau, CancellationToken ct = default)
    {
        YeuCauQuanLy();
        ArgumentNullException.ThrowIfNull(yeuCau);

        var hienTai = await repository.LayTatCaThamSoAsync(khoaCapNhat: false, ct);
        var sanBay = await repository.LayDanhSachSanBayAsync(khoa: false, ct);
        var soSanBayHoatDong = sanBay.Count(s => s.TrangThai);

        var giaTriMoi = KiemTraVaGhepThamSo(yeuCau, hienTai, soSanBayHoatDong);
        return TaoDanhSachTomTat(hienTai, giaTriMoi);
    }

    public Task CapNhatThamSoAsync(IReadOnlyList<ThayDoiThamSoDto> yeuCau, CancellationToken ct = default)
    {
        YeuCauQuanLy();
        ArgumentNullException.ThrowIfNull(yeuCau);

        return session.ExecuteInTransactionAsync(async token =>
        {
            var sanBay = await repository.LayDanhSachSanBayAsync(khoa: true, token);
            var hienTai = await repository.LayTatCaThamSoAsync(khoaCapNhat: true, token);
            var soSanBayHoatDong = sanBay.Count(s => s.TrangThai);

            var giaTriMoi = KiemTraVaGhepThamSo(yeuCau, hienTai, soSanBayHoatDong);
            var thayDoi = TaoDanhSachTomTat(hienTai, giaTriMoi);
            if (thayDoi.Count == 0)
            {
                return;
            }

            foreach (var muc in thayDoi)
            {
                var ok = await repository.CapNhatThamSoAsync(muc.TenThamSo, muc.GiaTriMoi, muc.RowVersion, token);
                if (!ok)
                {
                    throw new XungDotException(ThongBaoXungDot, "BR-6.6");
                }
            }

            var cu = thayDoi.ToDictionary(x => x.TenThamSo, x => x.GiaTriCu, StringComparer.Ordinal);
            var moi = thayDoi.ToDictionary(x => x.TenThamSo, x => x.GiaTriMoi, StringComparer.Ordinal);
            await nhatKy.GhiAsync(
                HanhDong.ThayDoiQuyDinh,
                "THAMSO",
                NhatKyHoTro.Json(cu),
                NhatKyHoTro.Json(moi),
                cancellationToken: token);
        }, cancellationToken: ct);
    }

    public async Task<SanBayQuanLyDto> LaySanBayAsync(string maSanBay, CancellationToken ct = default)
    {
        YeuCauQuanLy();
        var ma = KiemTraMaSanBay(maSanBay);
        var ds = await repository.LayDanhSachSanBayAsync(khoa: false, ct);
        return ds.FirstOrDefault(s => s.MaSanBay == ma)
            ?? throw new KhongTimThayException("Không tìm thấy sân bay.");
    }

    public Task ThemSanBayAsync(YeuCauSanBayDto yeuCau, CancellationToken ct = default)
    {
        YeuCauQuanLy();
        ArgumentNullException.ThrowIfNull(yeuCau);
        var ma = KiemTraMaSanBay(yeuCau.MaSanBay);
        var ten = KiemTraChuoi(yeuCau.TenSanBay, 100, "Tên sân bay", nameof(YeuCauSanBayDto.TenSanBay));
        var thanhPho = KiemTraChuoi(yeuCau.ThanhPho, 100, "Thành phố", nameof(YeuCauSanBayDto.ThanhPho));

        return session.ExecuteInTransactionAsync(async token =>
        {
            var thamSo = (await repository.LayTatCaThamSoAsync(khoaCapNhat: true, token))
                .ToDictionary(x => x.TenThamSo, x => x.GiaTri, StringComparer.Ordinal);
            var sanBay = await repository.LayDanhSachSanBayAsync(khoa: true, token);

            if (sanBay.Any(s => s.MaSanBay == ma))
            {
                throw new XungDotException("Mã sân bay đã tồn tại.", "BR-6.4");
            }

            if (yeuCau.TrangThai)
            {
                var toiDa = LayThamSoBatBuoc(thamSo, TenThamSo.SoSanBayToiDa);
                var dangHoatDong = sanBay.Count(s => s.TrangThai);
                if (dangHoatDong + 1 > toiDa)
                {
                    throw new DuLieuKhongHopLeException(
                        $"Số sân bay hoạt động không được vượt quá {toiDa}. Hãy tăng '{TenThamSo.SoSanBayToiDa}' hoặc ngừng sân bay khác trước.",
                        "BR-6.3",
                        nameof(YeuCauSanBayDto.TrangThai));
                }
            }

            var moi = new SanBayDto(ma, ten, thanhPho, yeuCau.TrangThai);
            await repository.ThemSanBayAsync(moi, token);
            await nhatKy.GhiAsync(
                HanhDong.ThayDoiQuyDinh,
                $"SANBAY {ma}",
                giaTriMoi: NhatKyHoTro.Json(moi),
                cancellationToken: token);
        }, cancellationToken: ct);
    }

    public Task SuaSanBayAsync(YeuCauSanBayDto yeuCau, CancellationToken ct = default)
    {
        YeuCauQuanLy();
        ArgumentNullException.ThrowIfNull(yeuCau);
        var ma = KiemTraMaSanBay(yeuCau.MaSanBay);
        var ten = KiemTraChuoi(yeuCau.TenSanBay, 100, "Tên sân bay", nameof(YeuCauSanBayDto.TenSanBay));
        var thanhPho = KiemTraChuoi(yeuCau.ThanhPho, 100, "Thành phố", nameof(YeuCauSanBayDto.ThanhPho));

        return session.ExecuteInTransactionAsync(async token =>
        {
            var thamSo = (await repository.LayTatCaThamSoAsync(khoaCapNhat: true, token))
                .ToDictionary(x => x.TenThamSo, x => x.GiaTri, StringComparer.Ordinal);
            var ds = await repository.LayDanhSachSanBayAsync(khoa: true, token);
            var cu = ds.FirstOrDefault(s => s.MaSanBay == ma)
                ?? throw new KhongTimThayException("Không tìm thấy sân bay.");

            if ((yeuCau.TenSanBayCu is not null && !string.Equals(cu.TenSanBay, yeuCau.TenSanBayCu, StringComparison.Ordinal))
                || (yeuCau.ThanhPhoCu is not null && !string.Equals(cu.ThanhPho, yeuCau.ThanhPhoCu, StringComparison.Ordinal))
                || (yeuCau.TrangThaiCu is not null && cu.TrangThai != yeuCau.TrangThaiCu.Value))
            {
                throw new XungDotException(ThongBaoXungDot, "BR-6.6");
            }

            if (cu.TenSanBay == ten && cu.ThanhPho == thanhPho && cu.TrangThai == yeuCau.TrangThai)
            {
                return;
            }

            var dangHoatDong = ds.Count(s => s.TrangThai);
            var sauKhiSua = dangHoatDong + (yeuCau.TrangThai ? 1 : 0) - (cu.TrangThai ? 1 : 0);
            KiemTraRangBuocSoSanBayHoatDong(sauKhiSua, thamSo, nameof(YeuCauSanBayDto.TrangThai));

            var moi = new SanBayDto(ma, ten, thanhPho, yeuCau.TrangThai);
            await repository.CapNhatSanBayAsync(moi, token);
            await nhatKy.GhiAsync(
                HanhDong.ThayDoiQuyDinh,
                $"SANBAY {ma}",
                NhatKyHoTro.Json(new { cu.TenSanBay, cu.ThanhPho, cu.TrangThai }),
                NhatKyHoTro.Json(new { moi.TenSanBay, moi.ThanhPho, moi.TrangThai }),
                cancellationToken: token);
        }, cancellationToken: ct);
    }

    public Task DatTrangThaiSanBayAsync(
        string maSanBay, bool hoatDong, bool? trangThaiCu = null, CancellationToken ct = default)
    {
        YeuCauQuanLy();
        var ma = KiemTraMaSanBay(maSanBay);

        return session.ExecuteInTransactionAsync(async token =>
        {
            var thamSo = (await repository.LayTatCaThamSoAsync(khoaCapNhat: true, token))
                .ToDictionary(x => x.TenThamSo, x => x.GiaTri, StringComparer.Ordinal);
            var ds = await repository.LayDanhSachSanBayAsync(khoa: true, token);
            var cu = ds.FirstOrDefault(s => s.MaSanBay == ma)
                ?? throw new KhongTimThayException("Không tìm thấy sân bay.");

            if (trangThaiCu is not null && cu.TrangThai != trangThaiCu.Value)
            {
                throw new XungDotException(ThongBaoXungDot, "BR-6.6");
            }

            if (cu.TrangThai == hoatDong)
            {
                return;
            }

            var dangHoatDong = ds.Count(s => s.TrangThai);
            var sauKhiSua = dangHoatDong + (hoatDong ? 1 : -1);
            KiemTraRangBuocSoSanBayHoatDong(sauKhiSua, thamSo, null);

            await repository.CapNhatSanBayAsync(new SanBayDto(cu.MaSanBay, cu.TenSanBay, cu.ThanhPho, hoatDong), token);
            await nhatKy.GhiAsync(
                HanhDong.ThayDoiQuyDinh,
                $"SANBAY {ma}",
                NhatKyHoTro.Json(new { cu.TrangThai }),
                NhatKyHoTro.Json(new { TrangThai = hoatDong }),
                cancellationToken: token);
        }, cancellationToken: ct);
    }

    public Task XoaSanBayAsync(string maSanBay, CancellationToken ct = default)
    {
        YeuCauQuanLy();
        var ma = KiemTraMaSanBay(maSanBay);

        return session.ExecuteInTransactionAsync(async token =>
        {
            var thamSo = (await repository.LayTatCaThamSoAsync(khoaCapNhat: true, token))
                .ToDictionary(x => x.TenThamSo, x => x.GiaTri, StringComparer.Ordinal);
            var ds = await repository.LayDanhSachSanBayAsync(khoa: true, token);
            var cu = ds.FirstOrDefault(s => s.MaSanBay == ma)
                ?? throw new KhongTimThayException("Không tìm thấy sân bay.");

            if (cu.DangDuocThamChieu)
            {
                throw new DuLieuKhongHopLeException(
                    "Không thể xóa sân bay đang được tham chiếu; chỉ có thể chuyển sang ngừng sử dụng.", "BR-6.4");
            }

            if (cu.TrangThai)
            {
                var sauKhiXoa = ds.Count(s => s.TrangThai) - 1;
                KiemTraRangBuocSoSanBayHoatDong(sauKhiXoa, thamSo, null);
            }

            await repository.XoaSanBayAsync(ma, token);
            await nhatKy.GhiAsync(
                HanhDong.ThayDoiQuyDinh,
                $"SANBAY {ma}",
                NhatKyHoTro.Json(new { cu.TenSanBay, cu.ThanhPho, cu.TrangThai }),
                NhatKyHoTro.Json(new { DaXoa = true }),
                cancellationToken: token);
        }, cancellationToken: ct);
    }

    public async Task<HangVeQuanLyDto> LayHangVeAsync(string maHangVe, CancellationToken ct = default)
    {
        YeuCauQuanLy();
        var ma = KiemTraMaHangVe(maHangVe);
        var ds = await repository.LayDanhSachHangVeAsync(khoa: false, ct);
        return ds.FirstOrDefault(h => h.MaHangVe == ma)
            ?? throw new KhongTimThayException("Không tìm thấy hạng vé.");
    }

    public Task ThemHangVeAsync(YeuCauHangVeDto yeuCau, CancellationToken ct = default)
    {
        YeuCauQuanLy();
        ArgumentNullException.ThrowIfNull(yeuCau);
        var ma = KiemTraMaHangVe(yeuCau.MaHangVe);
        var ten = KiemTraChuoi(yeuCau.TenHangVe, 50, "Tên hạng vé", nameof(YeuCauHangVeDto.TenHangVe));
        KiemTraTiLeDonGia(yeuCau.TiLeDonGia);

        return session.ExecuteInTransactionAsync(async token =>
        {
            var ds = await repository.LayDanhSachHangVeAsync(khoa: true, token);
            if (ds.Any(h => h.MaHangVe == ma))
            {
                throw new XungDotException("Mã hạng vé đã tồn tại.", "BR-6.4");
            }

            var moi = new HangVeDto(ma, ten, yeuCau.TiLeDonGia, yeuCau.TrangThai);
            await repository.ThemHangVeAsync(moi, token);
            await nhatKy.GhiAsync(
                HanhDong.ThayDoiQuyDinh,
                $"HANGVE {ma}",
                giaTriMoi: NhatKyHoTro.Json(moi),
                cancellationToken: token);
        }, cancellationToken: ct);
    }

    public Task SuaHangVeAsync(YeuCauHangVeDto yeuCau, CancellationToken ct = default)
    {
        YeuCauQuanLy();
        ArgumentNullException.ThrowIfNull(yeuCau);
        var ma = KiemTraMaHangVe(yeuCau.MaHangVe);
        var ten = KiemTraChuoi(yeuCau.TenHangVe, 50, "Tên hạng vé", nameof(YeuCauHangVeDto.TenHangVe));
        KiemTraTiLeDonGia(yeuCau.TiLeDonGia);

        return session.ExecuteInTransactionAsync(async token =>
        {
            var ds = await repository.LayDanhSachHangVeAsync(khoa: true, token);
            var cu = ds.FirstOrDefault(h => h.MaHangVe == ma)
                ?? throw new KhongTimThayException("Không tìm thấy hạng vé.");

            if ((yeuCau.TenHangVeCu is not null && !string.Equals(cu.TenHangVe, yeuCau.TenHangVeCu, StringComparison.Ordinal))
                || (yeuCau.TiLeDonGiaCu is not null && cu.TiLeDonGia != yeuCau.TiLeDonGiaCu.Value)
                || (yeuCau.TrangThaiCu is not null && cu.TrangThai != yeuCau.TrangThaiCu.Value))
            {
                throw new XungDotException(ThongBaoXungDot, "BR-6.6");
            }

            if (cu.TenHangVe == ten && cu.TiLeDonGia == yeuCau.TiLeDonGia && cu.TrangThai == yeuCau.TrangThai)
            {
                return;
            }

            if (cu.TrangThai && !yeuCau.TrangThai && ds.Count(h => h.TrangThai) <= 1)
            {
                throw new DuLieuKhongHopLeException(
                    "Phải luôn còn ít nhất 1 hạng vé đang hoạt động.", "BR-6.3", nameof(YeuCauHangVeDto.TrangThai));
            }

            var moi = new HangVeDto(ma, ten, yeuCau.TiLeDonGia, yeuCau.TrangThai);
            await repository.CapNhatHangVeAsync(moi, token);
            await nhatKy.GhiAsync(
                HanhDong.ThayDoiQuyDinh,
                $"HANGVE {ma}",
                NhatKyHoTro.Json(new { cu.TenHangVe, cu.TiLeDonGia, cu.TrangThai }),
                NhatKyHoTro.Json(new { moi.TenHangVe, moi.TiLeDonGia, moi.TrangThai }),
                cancellationToken: token);
        }, cancellationToken: ct);
    }

    public Task DatTrangThaiHangVeAsync(
        string maHangVe, bool hoatDong, bool? trangThaiCu = null, CancellationToken ct = default)
    {
        YeuCauQuanLy();
        var ma = KiemTraMaHangVe(maHangVe);

        return session.ExecuteInTransactionAsync(async token =>
        {
            var ds = await repository.LayDanhSachHangVeAsync(khoa: true, token);
            var cu = ds.FirstOrDefault(h => h.MaHangVe == ma)
                ?? throw new KhongTimThayException("Không tìm thấy hạng vé.");

            if (trangThaiCu is not null && cu.TrangThai != trangThaiCu.Value)
            {
                throw new XungDotException(ThongBaoXungDot, "BR-6.6");
            }

            if (cu.TrangThai == hoatDong)
            {
                return;
            }

            if (!hoatDong && ds.Count(h => h.TrangThai) <= 1)
            {
                throw new DuLieuKhongHopLeException("Phải luôn còn ít nhất 1 hạng vé đang hoạt động.", "BR-6.3");
            }

            await repository.CapNhatHangVeAsync(new HangVeDto(cu.MaHangVe, cu.TenHangVe, cu.TiLeDonGia, hoatDong), token);
            await nhatKy.GhiAsync(
                HanhDong.ThayDoiQuyDinh,
                $"HANGVE {ma}",
                NhatKyHoTro.Json(new { cu.TrangThai }),
                NhatKyHoTro.Json(new { TrangThai = hoatDong }),
                cancellationToken: token);
        }, cancellationToken: ct);
    }

    public Task XoaHangVeAsync(string maHangVe, CancellationToken ct = default)
    {
        YeuCauQuanLy();
        var ma = KiemTraMaHangVe(maHangVe);

        return session.ExecuteInTransactionAsync(async token =>
        {
            var ds = await repository.LayDanhSachHangVeAsync(khoa: true, token);
            var cu = ds.FirstOrDefault(h => h.MaHangVe == ma)
                ?? throw new KhongTimThayException("Không tìm thấy hạng vé.");

            if (cu.DangDuocThamChieu)
            {
                throw new DuLieuKhongHopLeException(
                    "Không thể xóa hạng vé đang được tham chiếu; chỉ có thể chuyển sang ngừng sử dụng.", "BR-6.4");
            }

            if (cu.TrangThai && ds.Count(h => h.TrangThai) <= 1)
            {
                throw new DuLieuKhongHopLeException("Phải luôn còn ít nhất 1 hạng vé đang hoạt động.", "BR-6.3");
            }

            await repository.XoaHangVeAsync(ma, token);
            await nhatKy.GhiAsync(
                HanhDong.ThayDoiQuyDinh,
                $"HANGVE {ma}",
                NhatKyHoTro.Json(new { cu.TenHangVe, cu.TiLeDonGia, cu.TrangThai }),
                NhatKyHoTro.Json(new { DaXoa = true }),
                cancellationToken: token);
        }, cancellationToken: ct);
    }

    private void YeuCauQuanLy()
    {
        if (!auth.DaDangNhap || auth.MaNguoiDung is null || !PhanQuyen.DuocPhep(auth.VaiTro, PhanQuyen.QuyDinh))
        {
            throw new KhongDuQuyenException(maQuyDinh: "BR-6.1");
        }
    }

    private static Dictionary<string, int> KiemTraVaGhepThamSo(
        IReadOnlyList<ThayDoiThamSoDto> yeuCau,
        IReadOnlyList<ThamSoDto> hienTai,
        int soSanBayHoatDong)
    {
        var banDoHienTai = hienTai.ToDictionary(x => x.TenThamSo, x => x, StringComparer.Ordinal);
        var ketQua = hienTai.ToDictionary(x => x.TenThamSo, x => x.GiaTri, StringComparer.Ordinal);
        var daGui = new HashSet<string>(StringComparer.Ordinal);

        foreach (var muc in yeuCau)
        {
            if (string.IsNullOrWhiteSpace(muc.TenThamSo) || !banDoHienTai.TryGetValue(muc.TenThamSo, out var goc))
            {
                throw new DuLieuKhongHopLeException($"Tham số '{muc.TenThamSo}' không hợp lệ.", "BR-6.2");
            }

            if (!daGui.Add(muc.TenThamSo))
            {
                throw new DuLieuKhongHopLeException($"Tham số '{muc.TenThamSo}' bị gửi trùng.", "BR-6.2");
            }

            if (muc.RowVersion is null || !goc.RowVersion.AsSpan().SequenceEqual(muc.RowVersion))
            {
                throw new XungDotException(ThongBaoXungDot, "BR-6.6");
            }

            ketQua[muc.TenThamSo] = muc.GiaTriMoi;
        }

        // Bắt buộc kiểm tra đủ toàn bộ bộ tham số hiển thị nếu phát hiện thiếu phiên bản khi submit form đầy đủ.
        if (daGui.Count != hienTai.Count)
        {
            throw new XungDotException(ThongBaoXungDot, "BR-6.6");
        }

        KiemTraMienThamSo(ketQua, soSanBayHoatDong);
        return ketQua;
    }

    private static void KiemTraMienThamSo(IReadOnlyDictionary<string, int> giaTri, int soSanBayHoatDong)
    {
        var soSanBayToiDa = LayThamSoBatBuoc(giaTri, TenThamSo.SoSanBayToiDa);
        if (soSanBayToiDa < 2 || soSanBayToiDa < soSanBayHoatDong)
        {
            throw new DuLieuKhongHopLeException(
                $"Số sân bay tối đa phải ≥ 2 và ≥ số sân bay đang hoạt động ({soSanBayHoatDong}).",
                "BR-6.3",
                TenThamSo.SoSanBayToiDa);
        }

        var thoiGianBay = LayThamSoBatBuoc(giaTri, TenThamSo.ThoiGianBayToiThieu);
        if (thoiGianBay is < 1 or > 1440)
        {
            throw new DuLieuKhongHopLeException(
                "Thời gian bay tối thiểu phải từ 1 đến 1.440 phút.",
                "BR-6.2",
                TenThamSo.ThoiGianBayToiThieu);
        }

        var trungGianToiDa = LayThamSoBatBuoc(giaTri, TenThamSo.SoSanBayTrungGianToiDa);
        var gioiHanTrungGian = Math.Max(0, soSanBayHoatDong - 2);
        if (trungGianToiDa < 0 || trungGianToiDa > gioiHanTrungGian)
        {
            throw new DuLieuKhongHopLeException(
                $"Số sân bay trung gian tối đa phải từ 0 đến {gioiHanTrungGian} (số sân bay hoạt động − 2).",
                "BR-6.2",
                TenThamSo.SoSanBayTrungGianToiDa);
        }

        var dungToiThieu = LayThamSoBatBuoc(giaTri, TenThamSo.ThoiGianDungToiThieu);
        if (dungToiThieu < 1)
        {
            throw new DuLieuKhongHopLeException(
                "Thời gian dừng tối thiểu phải ≥ 1 phút.",
                "BR-6.2",
                TenThamSo.ThoiGianDungToiThieu);
        }

        var dungToiDa = LayThamSoBatBuoc(giaTri, TenThamSo.ThoiGianDungToiDa);
        if (dungToiDa < dungToiThieu)
        {
            throw new DuLieuKhongHopLeException(
                "Thời gian dừng tối đa phải ≥ thời gian dừng tối thiểu.",
                "BR-6.2",
                TenThamSo.ThoiGianDungToiDa);
        }

        var ngayHuy = LayThamSoBatBuoc(giaTri, TenThamSo.SoNgayHuyPhieuTruocKhoiHanh);
        if (ngayHuy < 0)
        {
            throw new DuLieuKhongHopLeException(
                "Thời gian hủy phiếu trước khởi hành phải ≥ 0 ngày.",
                "BR-6.2",
                TenThamSo.SoNgayHuyPhieuTruocKhoiHanh);
        }

        var ngayDat = LayThamSoBatBuoc(giaTri, TenThamSo.SoNgayDatVeTruocToiThieu);
        if (ngayDat <= ngayHuy)
        {
            throw new DuLieuKhongHopLeException(
                "Thời gian chậm nhất đặt vé trước khởi hành phải lớn hơn thời gian hủy phiếu.",
                "BR-6.2",
                TenThamSo.SoNgayDatVeTruocToiThieu);
        }

        if (giaTri.TryGetValue(TenThamSo.RateLimitTaiKhoanMoiPhut, out var rlTk) && rlTk < 1)
        {
            throw new DuLieuKhongHopLeException(
                "Giới hạn thao tác theo tài khoản phải ≥ 1 lần/phút.",
                "BR-6.2",
                TenThamSo.RateLimitTaiKhoanMoiPhut);
        }

        if (giaTri.TryGetValue(TenThamSo.RateLimitIPMoiPhut, out var rlIp) && rlIp < 1)
        {
            throw new DuLieuKhongHopLeException(
                "Giới hạn yêu cầu theo IP phải ≥ 1 lần/phút.",
                "BR-6.2",
                TenThamSo.RateLimitIPMoiPhut);
        }
    }

    private static List<ThayDoiThamSoTomTatDto> TaoDanhSachTomTat(
        IReadOnlyList<ThamSoDto> hienTai,
        IReadOnlyDictionary<string, int> giaTriMoi)
    {
        var ketQua = new List<ThayDoiThamSoTomTatDto>();
        foreach (var goc in hienTai)
        {
            var moi = giaTriMoi[goc.TenThamSo];
            if (moi != goc.GiaTri)
            {
                var meta = DanhMucThamSoMeta.Lay(goc.TenThamSo);
                ketQua.Add(new ThayDoiThamSoTomTatDto(
                    goc.TenThamSo, meta.TenHienThi, goc.MoTa, goc.GiaTri, moi, goc.RowVersion));
            }
        }

        return ketQua;
    }

    private static void KiemTraRangBuocSoSanBayHoatDong(
        int sauKhiThayDoi, IReadOnlyDictionary<string, int> thamSo, string? tenTruong)
    {
        if (sauKhiThayDoi < 2)
        {
            throw new DuLieuKhongHopLeException("Phải luôn còn ít nhất 2 sân bay đang hoạt động.", "BR-6.3", tenTruong);
        }

        var toiDa = LayThamSoBatBuoc(thamSo, TenThamSo.SoSanBayToiDa);
        if (sauKhiThayDoi > toiDa)
        {
            throw new DuLieuKhongHopLeException(
                $"Số sân bay đang hoạt động không được vượt quá {toiDa}.", "BR-6.3", tenTruong);
        }

        var trungGianToiDa = LayThamSoBatBuoc(thamSo, TenThamSo.SoSanBayTrungGianToiDa);
        if (sauKhiThayDoi - 2 < trungGianToiDa)
        {
            throw new DuLieuKhongHopLeException(
                $"Không thể giảm số sân bay hoạt động xuống {sauKhiThayDoi} khi '{TenThamSo.SoSanBayTrungGianToiDa}' đang là {trungGianToiDa}. Hãy giảm tham số này trước.",
                "BR-6.3",
                tenTruong);
        }
    }

    private static int LayThamSoBatBuoc(IReadOnlyDictionary<string, int> thamSo, string ten) =>
        thamSo.TryGetValue(ten, out var giaTri)
            ? giaTri
            : throw new InvalidOperationException($"Thiếu tham số '{ten}' trong THAMSO.");

    private static string KiemTraMaSanBay(string? maSanBay)
    {
        var ma = QuyTacChuyenBay.ChuanMa(maSanBay);
        if (!QuyTacChuyenBay.LaMaHopLe(ma, 3, 10))
        {
            throw new DuLieuKhongHopLeException(
                "Mã sân bay phải gồm 3–10 ký tự chữ in hoa hoặc số (A–Z, 0–9).",
                "BR-6.2",
                nameof(YeuCauSanBayDto.MaSanBay));
        }

        return ma;
    }

    private static string KiemTraMaHangVe(string? maHangVe)
    {
        var ma = QuyTacChuyenBay.ChuanMa(maHangVe);
        if (!QuyTacChuyenBay.LaMaHopLe(ma, 2, 10))
        {
            throw new DuLieuKhongHopLeException(
                "Mã hạng vé phải gồm 2–10 ký tự chữ in hoa hoặc số (A–Z, 0–9).",
                "BR-6.2",
                nameof(YeuCauHangVeDto.MaHangVe));
        }

        return ma;
    }

    private static string KiemTraChuoi(string? giaTri, int doDaiToiDa, string nhan, string tenTruong)
    {
        var sach = giaTri?.Trim() ?? "";
        if (sach.Length == 0 || sach.Length > doDaiToiDa)
        {
            throw new DuLieuKhongHopLeException(
                $"{nhan} bắt buộc và tối đa {doDaiToiDa} ký tự.", "BR-6.2", tenTruong);
        }

        return sach;
    }

    private static void KiemTraTiLeDonGia(decimal tiLe)
    {
        if (tiLe <= 0 || tiLe > 999.99m || decimal.Round(tiLe, 2) != tiLe)
        {
            throw new DuLieuKhongHopLeException(
                "Tỉ lệ đơn giá phải > 0, tối đa 999,99 và tối đa 2 chữ số thập phân.",
                "BR-6.2",
                nameof(YeuCauHangVeDto.TiLeDonGia));
        }
    }
}
