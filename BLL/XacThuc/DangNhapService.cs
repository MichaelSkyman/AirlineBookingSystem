using System.Security.Cryptography;
using System.Text;
using AirlineBooking.BLL.BaoMat;
using AirlineBooking.BLL.HeThong;
using AirlineBooking.Common.HeThong;
using AirlineBooking.DAL.HeThong;
using Microsoft.Extensions.Logging;

namespace AirlineBooking.BLL.XacThuc;

public sealed class DangNhapService(
    INguoiDungRepository repository,
    IMatKhauHasher hasher,
    BoDemDangNhapSai boDem,
    INhatKyService nhatKy,
    IAuthContext authContext,
    ILogger<DangNhapService> logger) : IDangNhapService
{
    private const int DoDaiTenToiDa = 50;

    /// <summary>
    /// Chuỗi băm của một mật khẩu bỏ đi, cùng work factor: tài khoản không tồn tại vẫn tốn thời gian kiểm tra
    /// như tài khoản có thật.
    /// </summary>
    private static string? _bamGia;

    public async Task<KetQuaDangNhap> DangNhapAsync(
        string? tenDangNhap, string? matKhau, CancellationToken ct = default)
    {
        var ten = tenDangNhap?.Trim() ?? "";
        if (ten.Length == 0 || string.IsNullOrEmpty(matKhau))
        {
            return new KetQuaDangNhap(TrangThaiDangNhap.SaiThongTin);
        }

        var khoa = BoDemDangNhapSai.Khoa(ten);
        if (!boDem.TryBatDau(khoa, out var conLai))
        {
            await GhiTuChoiAsync(HanhDong.DangNhapThatBai, $"TaiKhoan {ten}", null, ct);
            return new KetQuaDangNhap(TrangThaiDangNhap.TamKhoa, ConLai: conLai);
        }

        NguoiDungKemMatKhau? taiKhoan = null;
        bool vuaKhoa;
        var daKetThuc = false;
        try
        {
            // Chỉ tra tên ASCII: so sánh theo collation có thể coi ký tự toàn khổ bằng ký tự thường,
            // làm một tài khoản có nhiều khóa đếm và lách được giới hạn 5 lần.
            if (ten.Length <= DoDaiTenToiDa && ten.All(c => c is > ' ' and <= '~'))
            {
                taiKhoan = await repository.TimTheoTenAsync(ten, ct);
            }

            _bamGia ??= hasher.Bam("khong-co-tai-khoan-nay");
            var dungMatKhau = hasher.KiemTra(matKhau, taiKhoan?.MatKhauBam ?? _bamGia)
                && !QuyTacMatKhau.QuaDai(matKhau);

            if (dungMatKhau && taiKhoan is { NguoiDung.TrangThai: true })
            {
                var nguoiDung = taiKhoan.NguoiDung;
                await nhatKy.GhiAsync(
                    HanhDong.DangNhap, $"NGUOIDUNG {nguoiDung.MaNguoiDung}",
                    giaTriMoi: DiaChi(), maNguoiDung: nguoiDung.MaNguoiDung, cancellationToken: ct);
                boDem.GhiThanhCong(khoa);
                daKetThuc = true;
                return new KetQuaDangNhap(TrangThaiDangNhap.ThanhCong, nguoiDung, DauPhien(taiKhoan.MatKhauBam));
            }

            vuaKhoa = boDem.GhiThatBai(khoa);
            daKetThuc = true;
        }
        finally
        {
            if (!daKetThuc)
            {
                boDem.Huy(khoa);
            }
        }

        var maNguoiDung = taiKhoan?.NguoiDung.MaNguoiDung;
        var doiTuong = maNguoiDung is null ? $"TaiKhoan {ten}" : $"NGUOIDUNG {maNguoiDung}";
        await GhiTuChoiAsync(HanhDong.DangNhapThatBai, doiTuong, maNguoiDung, ct);
        if (!vuaKhoa)
        {
            return new KetQuaDangNhap(TrangThaiDangNhap.SaiThongTin);
        }

        await GhiTuChoiAsync(HanhDong.KhoaDangNhap, doiTuong, maNguoiDung, ct);
        return new KetQuaDangNhap(TrangThaiDangNhap.TamKhoa, ConLai: BoDemDangNhapSai.ThoiGianKhoa);
    }

    public async Task<NguoiDung?> KiemTraPhienAsync(int maNguoiDung, string dauPhien, CancellationToken ct = default)
    {
        var taiKhoan = await repository.TimTheoMaAsync(maNguoiDung, ct: ct);
        return taiKhoan is { NguoiDung.TrangThai: true } && DauPhien(taiKhoan.MatKhauBam) == dauPhien
            ? taiKhoan.NguoiDung
            : null;
    }

    public Task GhiDangXuatAsync(CancellationToken ct = default) =>
        nhatKy.GhiAsync(
            HanhDong.DangXuat, $"NGUOIDUNG {authContext.MaNguoiDung}", giaTriMoi: DiaChi(), cancellationToken: ct);

    public static string DauPhien(string matKhauBam) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(matKhauBam)))[..16];

    private string DiaChi() => NhatKyHoTro.Json(new { ip = authContext.DiaChiIp });

    private Task GhiTuChoiAsync(string hanhDong, string doiTuong, int? maNguoiDung, CancellationToken ct) =>
        nhatKy.GhiTuChoiAsync(logger, hanhDong, doiTuong, DiaChi(), maNguoiDung, ct);
}
