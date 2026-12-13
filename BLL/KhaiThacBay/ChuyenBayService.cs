using AirlineBooking.BLL.HeThong;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.HeThong;
using AirlineBooking.Common.Loi;
using AirlineBooking.Common.ThoiGian;
using AirlineBooking.DAL.Data;
using AirlineBooking.DAL.HeThong;
using AirlineBooking.DAL.KhaiThacBay;

namespace AirlineBooking.BLL.KhaiThacBay;

public sealed class ChuyenBayService(
    IDbSession session,
    IChuyenBayRepository repository,
    IThamSoRepository thamSo,
    IAuthContext auth,
    IDongHo dongHo,
    INhatKyService nhatKy) : IChuyenBayService
{
    public Task<IReadOnlyList<TomTatChuyenBayDto>> DanhSachAsync(CancellationToken ct = default)
    {
        QuyTacChuyenBay.YeuCauQuyen(auth);
        return repository.DanhSachAsync(ct);
    }

    public async Task<DuLieuKhoiTaoBm1Dto> KhoiTaoBm1Async(CancellationToken ct = default)
    {
        QuyTacChuyenBay.YeuCauQuyen(auth);
        var sanBay = await repository.LaySanBayHoatDongAsync(khoaDoc: false, ct);
        var hangVe = await repository.LayHangVeHoatDongAsync(khoaDoc: false, ct);
        var quyDinh = await QuyTacChuyenBay.DocQuyDinhAsync(thamSo, khoaDoc: false, ct);
        return new DuLieuKhoiTaoBm1Dto(sanBay, hangVe, quyDinh);
    }

    public async Task<ChiTietChuyenBayDto> LayChiTietAsync(string maChuyenBay, CancellationToken ct = default)
    {
        QuyTacChuyenBay.YeuCauQuyen(auth);
        var ma = QuyTacChuyenBay.KiemTraMaChuyenBay(maChuyenBay);
        return await repository.LayChiTietAsync(ma, ct)
            ?? throw new KhongTimThayException("Không tìm thấy chuyến bay.");
    }

    public async Task<(bool HopLe, string? ThongBao)> KiemTraMaChuyenBayAsync(
        string? maChuyenBay, CancellationToken ct = default)
    {
        QuyTacChuyenBay.YeuCauQuyen(auth);
        var ma = QuyTacChuyenBay.ChuanMa(maChuyenBay);
        if (!QuyTacChuyenBay.LaMaHopLe(ma, 3, 10))
        {
            return (false, "Mã không hợp lệ (3–10 ký tự A–Z, 0–9) – BR-1.1");
        }

        if (await repository.TonTaiMaAsync(ma, khoa: false, ct))
        {
            return (false, "Mã chuyến bay đã tồn tại – BR-1.1");
        }

        return (true, null);
    }

    public Task<string> TaoAsync(YeuCauLuuChuyenBayDto yeuCau, CancellationToken ct = default)
    {
        QuyTacChuyenBay.YeuCauQuyen(auth);
        ArgumentNullException.ThrowIfNull(yeuCau);
        var ma = QuyTacChuyenBay.KiemTraMaChuyenBay(yeuCau.MaChuyenBay);

        return session.ExecuteInTransactionAsync(async token =>
        {
            if (await repository.TonTaiMaAsync(ma, khoa: true, token))
            {
                throw new XungDotException("Mã chuyến bay đã tồn tại.", "BR-1.1");
            }

            var quyDinh = await QuyTacChuyenBay.DocQuyDinhAsync(thamSo, khoaDoc: true, token);
            var sanBay = await repository.LaySanBayHoatDongAsync(khoaDoc: true, token);
            var hangVe = await repository.LayHangVeHoatDongAsync(khoaDoc: true, token);

            var (chuyenBay, dsHangVe, dsTrungGian) = QuyTacChuyenBay.KiemTraVaChuanHoa(
                ma, yeuCau, sanBay, hangVe, quyDinh, dongHo.BayGio);

            await repository.ThemAsync(chuyenBay, dsHangVe, dsTrungGian, token);
            await nhatKy.GhiAsync(
                HanhDong.ThemChuyenBay,
                $"CHUYENBAY {ma}",
                giaTriMoi: NhatKyHoTro.Json(new
                {
                    chuyenBay.MaSanBayDi,
                    chuyenBay.MaSanBayDen,
                    chuyenBay.NgayGioKhoiHanh,
                    chuyenBay.ThoiGianBay,
                    chuyenBay.DonGia,
                    TongSoGhe = dsHangVe.Sum(x => x.SoGhe),
                    SoSanBayTrungGian = dsTrungGian.Count,
                }),
                cancellationToken: token);

            return ma;
        }, cancellationToken: ct);
    }

    public Task SuaAsync(string maChuyenBayGoc, YeuCauLuuChuyenBayDto yeuCau, CancellationToken ct = default)
    {
        QuyTacChuyenBay.YeuCauQuyen(auth);
        ArgumentNullException.ThrowIfNull(yeuCau);
        var maGoc = QuyTacChuyenBay.KiemTraMaChuyenBay(maChuyenBayGoc);
        var maMoi = QuyTacChuyenBay.KiemTraMaChuyenBay(yeuCau.MaChuyenBay);
        if (maGoc != maMoi)
        {
            throw new DuLieuKhongHopLeException(
                "Không thể thay đổi mã chuyến bay khi sửa lịch.",
                "BR-1.7",
                nameof(YeuCauLuuChuyenBayDto.MaChuyenBay));
        }

        return session.ExecuteInTransactionAsync(async token =>
        {
            var trangThai = await repository.KhoaVaKiemTraSuaXoaAsync(maGoc, token);
            switch (trangThai)
            {
                case TrangThaiSuaXoaChuyenBay.KhongTonTai:
                case TrangThaiSuaXoaChuyenBay.DaXoa:
                    throw new KhongTimThayException("Không tìm thấy chuyến bay.");
                case TrangThaiSuaXoaChuyenBay.DaPhatSinhGiaoDich:
                    throw new XungDotException(
                        "Chuyến bay đã có vé hoặc phiếu đặt chỗ, không thể sửa.", "BR-1.7");
            }

            var cu = await repository.LayChiTietAsync(maGoc, token)
                ?? throw new KhongTimThayException("Không tìm thấy chuyến bay.");

            var quyDinh = await QuyTacChuyenBay.DocQuyDinhAsync(thamSo, khoaDoc: true, token);
            var sanBay = await repository.LaySanBayHoatDongAsync(khoaDoc: true, token);
            var hangVe = await repository.LayHangVeHoatDongAsync(khoaDoc: true, token);

            var (chuyenBay, dsHangVe, dsTrungGian) = QuyTacChuyenBay.KiemTraVaChuanHoa(
                maGoc, yeuCau, sanBay, hangVe, quyDinh, dongHo.BayGio);

            await repository.CapNhatAsync(chuyenBay, dsHangVe, dsTrungGian, token);
            await nhatKy.GhiAsync(
                HanhDong.SuaChuyenBay,
                $"CHUYENBAY {maGoc}",
                giaTriCu: NhatKyHoTro.Json(new
                {
                    cu.ChuyenBay.MaSanBayDi,
                    cu.ChuyenBay.MaSanBayDen,
                    cu.ChuyenBay.NgayGioKhoiHanh,
                    cu.ChuyenBay.ThoiGianBay,
                    cu.ChuyenBay.DonGia,
                    TongSoGhe = cu.HangVe.Sum(x => x.SoGhe),
                    SoSanBayTrungGian = cu.SanBayTrungGian.Count,
                }),
                giaTriMoi: NhatKyHoTro.Json(new
                {
                    chuyenBay.MaSanBayDi,
                    chuyenBay.MaSanBayDen,
                    chuyenBay.NgayGioKhoiHanh,
                    chuyenBay.ThoiGianBay,
                    chuyenBay.DonGia,
                    TongSoGhe = dsHangVe.Sum(x => x.SoGhe),
                    SoSanBayTrungGian = dsTrungGian.Count,
                }),
                cancellationToken: token);
        }, cancellationToken: ct);
    }

    public Task XoaAsync(string maChuyenBay, CancellationToken ct = default)
    {
        QuyTacChuyenBay.YeuCauQuyen(auth);
        var ma = QuyTacChuyenBay.KiemTraMaChuyenBay(maChuyenBay);

        return session.ExecuteInTransactionAsync(async token =>
        {
            var trangThai = await repository.KhoaVaKiemTraSuaXoaAsync(ma, token);
            switch (trangThai)
            {
                case TrangThaiSuaXoaChuyenBay.KhongTonTai:
                case TrangThaiSuaXoaChuyenBay.DaXoa:
                    throw new KhongTimThayException("Không tìm thấy chuyến bay.");
                case TrangThaiSuaXoaChuyenBay.DaPhatSinhGiaoDich:
                    throw new XungDotException(
                        "Chuyến bay đã có vé hoặc phiếu đặt chỗ, không thể xóa.", "BR-1.7");
            }

            await repository.XoaMemAsync(ma, token);
            await nhatKy.GhiAsync(
                HanhDong.XoaChuyenBay,
                $"CHUYENBAY {ma}",
                giaTriCu: NhatKyHoTro.Json(new { DaXoa = false }),
                giaTriMoi: NhatKyHoTro.Json(new { DaXoa = true }),
                cancellationToken: token);
        }, cancellationToken: ct);
    }
}
