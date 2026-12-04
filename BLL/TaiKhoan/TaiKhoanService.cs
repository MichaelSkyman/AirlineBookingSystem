using System.Text.RegularExpressions;
using AirlineBooking.BLL.BaoMat;
using AirlineBooking.BLL.HeThong;
using AirlineBooking.BLL.XacThuc;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.HeThong;
using AirlineBooking.Common.Loi;
using AirlineBooking.DAL.Data;
using AirlineBooking.DAL.HeThong;

namespace AirlineBooking.BLL.TaiKhoan;

public sealed partial class TaiKhoanService(
    INguoiDungRepository repository,
    IDbSession session,
    IMatKhauHasher hasher,
    INhatKyService nhatKy,
    IAuthContext authContext,
    BoDemDangNhapSai boDem) : ITaiKhoanService
{
    [GeneratedRegex(@"\A[A-Za-z0-9._-]{3,50}\z")]
    private static partial Regex MauTenDangNhap();

    public Task<IReadOnlyList<NguoiDung>> DanhSachAsync(CancellationToken ct = default)
    {
        YeuCauQuanTri();
        return repository.DanhSachAsync(ct);
    }

    public async Task<NguoiDung> LayAsync(int maNguoiDung, CancellationToken ct = default)
    {
        YeuCauQuanTri();
        var taiKhoan = await repository.TimTheoMaAsync(maNguoiDung, ct: ct);
        return taiKhoan?.NguoiDung ?? throw KhongCo();
    }

    public async Task<int> TaoAsync(
        string? tenDangNhap, string? hoTen, string? vaiTro, string? matKhau, CancellationToken ct = default)
    {
        YeuCauQuanTri();
        var ten = tenDangNhap?.Trim() ?? "";
        if (!MauTenDangNhap().IsMatch(ten))
        {
            throw new DuLieuKhongHopLeException(
                "Tên đăng nhập gồm 3–50 ký tự: chữ không dấu, số, dấu chấm, gạch dưới, gạch ngang.",
                tenTruong: "TenDangNhap");
        }

        var hoTenSach = ChuanHoTen(hoTen);
        var vaiTroDung = ChuanVaiTro(vaiTro);
        QuyTacMatKhau.KiemTra(matKhau);
        var bam = hasher.Bam(matKhau!); // băm trước khi mở giao dịch vì bcrypt chậm

        return await session.ExecuteInTransactionAsync(
            async t =>
            {
                if (await repository.TimTheoTenAsync(ten, t) is not null)
                {
                    throw new XungDotException("Tên đăng nhập đã tồn tại.");
                }

                var ma = await repository.ThemAsync(ten, bam, hoTenSach, vaiTroDung, t);
                await nhatKy.GhiAsync(
                    HanhDong.TaoTaiKhoan, $"NGUOIDUNG {ma}",
                    giaTriMoi: NhatKyHoTro.Json(new { TenDangNhap = ten, HoTen = hoTenSach, VaiTro = vaiTroDung }),
                    cancellationToken: t);
                return ma;
            },
            cancellationToken: ct);
    }

    public async Task SuaAsync(int maNguoiDung, string? hoTen, string? vaiTro, CancellationToken ct = default)
    {
        YeuCauQuanTri();
        var hoTenSach = ChuanHoTen(hoTen);
        var vaiTroDung = ChuanVaiTro(vaiTro);

        await session.ExecuteInTransactionAsync(
            async t =>
            {
                var soQuanTri = await repository.DemVaKhoaQuanTriHoatDongAsync(t);
                var cu = await LayDeSuaAsync(maNguoiDung, t);
                var doiVaiTro = cu.VaiTro != vaiTroDung;
                if (!doiVaiTro && cu.HoTen == hoTenSach)
                {
                    return;
                }

                if (doiVaiTro)
                {
                    if (maNguoiDung == authContext.MaNguoiDung)
                    {
                        throw new DuLieuKhongHopLeException(
                            "Không thể tự đổi vai trò của chính mình.", tenTruong: "VaiTro");
                    }

                    GiuQuanTriCuoi(cu, soQuanTri);
                }

                await repository.CapNhatThongTinAsync(maNguoiDung, hoTenSach, vaiTroDung, t);
                await nhatKy.GhiAsync(
                    doiVaiTro ? HanhDong.DoiVaiTro : HanhDong.SuaTaiKhoan, $"NGUOIDUNG {maNguoiDung}",
                    NhatKyHoTro.Json(new { cu.HoTen, cu.VaiTro }),
                    NhatKyHoTro.Json(new { HoTen = hoTenSach, VaiTro = vaiTroDung }),
                    cancellationToken: t);
            },
            cancellationToken: ct);
    }

    public async Task DatTrangThaiAsync(int maNguoiDung, bool hoatDong, CancellationToken ct = default)
    {
        YeuCauQuanTri();
        if (!hoatDong && maNguoiDung == authContext.MaNguoiDung)
        {
            throw new DuLieuKhongHopLeException("Không thể tự khóa tài khoản của chính mình.");
        }

        var tenDangNhap = await session.ExecuteInTransactionAsync(
            async t =>
            {
                var soQuanTri = await repository.DemVaKhoaQuanTriHoatDongAsync(t);
                var cu = await LayDeSuaAsync(maNguoiDung, t);
                // Mở khóa tài khoản đang hoạt động vẫn ghi nhật ký vì nó gỡ khóa tạm 15 phút.
                if (!hoatDong && !cu.TrangThai)
                {
                    return cu.TenDangNhap;
                }

                if (!hoatDong)
                {
                    GiuQuanTriCuoi(cu, soQuanTri);
                }

                if (cu.TrangThai != hoatDong)
                {
                    await repository.DatTrangThaiAsync(maNguoiDung, hoatDong, t);
                }

                await nhatKy.GhiAsync(
                    hoatDong ? HanhDong.MoKhoaTaiKhoan : HanhDong.KhoaTaiKhoan, $"NGUOIDUNG {maNguoiDung}",
                    NhatKyHoTro.Json(new { cu.TrangThai }),
                    NhatKyHoTro.Json(new { TrangThai = hoatDong }),
                    cancellationToken: t);
                return cu.TenDangNhap;
            },
            cancellationToken: ct);

        if (hoatDong)
        {
            boDem.Xoa(tenDangNhap);
        }
    }

    public async Task DatLaiMatKhauAsync(int maNguoiDung, string? matKhauMoi, CancellationToken ct = default)
    {
        YeuCauQuanTri();
        QuyTacMatKhau.KiemTra(matKhauMoi);
        var bam = hasher.Bam(matKhauMoi!);

        var tenDangNhap = await session.ExecuteInTransactionAsync(
            async t =>
            {
                var cu = await LayDeSuaAsync(maNguoiDung, t);
                await repository.DoiMatKhauAsync(maNguoiDung, bam, t);
                await nhatKy.GhiAsync(HanhDong.DatLaiMatKhau, $"NGUOIDUNG {maNguoiDung}", cancellationToken: t);
                return cu.TenDangNhap;
            },
            cancellationToken: ct);

        boDem.Xoa(tenDangNhap);
    }

    private async Task<NguoiDung> LayDeSuaAsync(int maNguoiDung, CancellationToken ct) =>
        (await repository.TimTheoMaAsync(maNguoiDung, khoaDeSua: true, ct))?.NguoiDung ?? throw KhongCo();

    private static KhongTimThayException KhongCo() => new("Không tìm thấy tài khoản.");

    private static void GiuQuanTriCuoi(NguoiDung cu, int soQuanTriHoatDong)
    {
        if (cu is { VaiTro: VaiTro.QuanTriHeThong, TrangThai: true } && soQuanTriHoatDong <= 1)
        {
            throw new DuLieuKhongHopLeException("Phải còn ít nhất một Quản trị hệ thống đang hoạt động.");
        }
    }

    private void YeuCauQuanTri()
    {
        if (!authContext.CoVaiTro(VaiTro.QuanTriHeThong))
        {
            throw new KhongDuQuyenException(maQuyDinh: "SE-3");
        }
    }

    private static string ChuanHoTen(string? hoTen)
    {
        var sach = hoTen?.Trim() ?? "";
        return sach.Length is > 0 and <= 100
            ? sach
            : throw new DuLieuKhongHopLeException("Họ tên bắt buộc, tối đa 100 ký tự.", tenTruong: "HoTen");
    }

    private static string ChuanVaiTro(string? vaiTro) =>
        vaiTro is not null && VaiTro.TatCa.Contains(vaiTro)
            ? vaiTro
            : throw new DuLieuKhongHopLeException("Vai trò không hợp lệ.", tenTruong: "VaiTro");
}
