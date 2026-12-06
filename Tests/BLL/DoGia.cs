using System.Data;
using AirlineBooking.BLL.BaoMat;
using AirlineBooking.BLL.HeThong;
using AirlineBooking.Common.HeThong;
using AirlineBooking.Common.Loi;
using AirlineBooking.Common.ThoiGian;
using AirlineBooking.DAL.Data;
using AirlineBooking.DAL.HeThong;
using Microsoft.Data.SqlClient;

namespace AirlineBooking.Tests.BLL;

internal sealed class ThoiGianGia : TimeProvider
{
    public DateTimeOffset Utc { get; set; } = new(2026, 12, 5, 1, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Utc;

    public void Troi(TimeSpan khoang) => Utc += khoang;
}

internal sealed class DongHoGia : IDongHo
{
    public DateTime BayGio { get; set; } = new(2026, 12, 5, 8, 0, 0);

    public DateOnly HomNay => DateOnly.FromDateTime(BayGio);
}

internal sealed class AuthGia : IAuthContext
{
    public bool DaDangNhap => MaNguoiDung is not null;
    public int? MaNguoiDung { get; set; }
    public string? TenDangNhap { get; set; }
    public string? HoTen { get; set; }
    public string? VaiTro { get; set; }
    public string? DiaChiIp { get; set; } = "10.0.0.1";
    public bool CoVaiTro(params string[] cacVaiTro) => VaiTro is not null && cacVaiTro.Contains(VaiTro);
}

/// <summary>Băm giả cho nhanh; bcrypt thật được kiểm tra riêng.</summary>
internal sealed class HasherGia : IMatKhauHasher
{
    private int _soLanKiemTra;

    public int SoLanKiemTra => _soLanKiemTra;

    public string Bam(string matKhau) => "bam:" + matKhau;

    public bool KiemTra(string matKhau, string matKhauBam)
    {
        Interlocked.Increment(ref _soLanKiemTra);
        return matKhauBam == "bam:" + matKhau;
    }
}

internal sealed class PhienGia : IDbSession
{
    public bool InTransaction { get; private set; }
    public int SoCommit { get; private set; }
    public int SoRollback { get; private set; }

    public Task<SqlCommand> CreateCommandAsync(string sql, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Test đơn vị không chạy SQL.");

    public Task BeginTransactionAsync(
        IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken cancellationToken = default)
    {
        Assert.False(InTransaction);
        InTransaction = true;
        return Task.CompletedTask;
    }

    public Task CommitAsync(CancellationToken cancellationToken = default)
    {
        Assert.True(InTransaction);
        InTransaction = false;
        SoCommit++;
        return Task.CompletedTask;
    }

    public Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        InTransaction = false;
        SoRollback++;
        return Task.CompletedTask;
    }

    public void Dispose()
    {
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

internal sealed record DongNhatKy(string HanhDong, string DoiTuong, string? Cu, string? Moi, int? MaNguoiDung);

internal sealed class NhatKyGia : INhatKyService
{
    private readonly object _khoa = new();

    public List<DongNhatKy> Dong { get; } = [];

    public bool NemLoi { get; set; }

    public Task GhiAsync(string hanhDong, string doiTuong, string? giaTriCu = null, string? giaTriMoi = null,
        int? maNguoiDung = null, CancellationToken cancellationToken = default)
    {
        if (NemLoi)
        {
            throw new InvalidOperationException("CSDL lỗi");
        }

        lock (_khoa)
        {
            Dong.Add(new DongNhatKy(hanhDong, doiTuong, giaTriCu, giaTriMoi, maNguoiDung));
        }

        return Task.CompletedTask;
    }
}

internal sealed class KhoNguoiDungGia : INguoiDungRepository
{
    private readonly Dictionary<int, NguoiDungKemMatKhau> _bang = [];

    /// <summary>Đặt để giữ các lượt tra cứu lại, mô phỏng yêu cầu song song.</summary>
    public TaskCompletionSource? Cong { get; set; }

    public bool LoiKetNoi { get; set; }

    public List<string> TenDaTra { get; } = [];

    public int Them(string ten, string vaiTro, bool hoatDong = true, string matKhau = "MatKhau123")
    {
        var ma = _bang.Count + 1;
        _bang[ma] = new(new NguoiDung(ma, ten, "Họ tên " + ten, vaiTro, hoatDong), "bam:" + matKhau);
        return ma;
    }

    public NguoiDungKemMatKhau Dong(int ma) => _bang[ma];

    public async Task<NguoiDungKemMatKhau?> TimTheoTenAsync(string tenDangNhap, CancellationToken ct = default)
    {
        lock (TenDaTra)
        {
            TenDaTra.Add(tenDangNhap);
        }

        if (LoiKetNoi)
        {
            throw new TimeoutException();
        }

        if (Cong is not null)
        {
            await Cong.Task;
        }

        return _bang.Values.FirstOrDefault(
            x => string.Equals(x.NguoiDung.TenDangNhap, tenDangNhap, StringComparison.OrdinalIgnoreCase));
    }

    public Task<NguoiDungKemMatKhau?> TimTheoMaAsync(int maNguoiDung, bool khoaDeSua = false,
        CancellationToken ct = default) => Task.FromResult(_bang.GetValueOrDefault(maNguoiDung));

    public Task<IReadOnlyList<NguoiDung>> DanhSachAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<NguoiDung>>(_bang.Values.Select(x => x.NguoiDung).ToList());

    public Task<int> ThemAsync(string tenDangNhap, string matKhauBam, string hoTen, string vaiTro,
        CancellationToken ct = default)
    {
        if (_bang.Values.Any(x => x.NguoiDung.TenDangNhap == tenDangNhap))
        {
            throw new XungDotException("trùng");
        }

        var ma = _bang.Count + 1;
        _bang[ma] = new(new NguoiDung(ma, tenDangNhap, hoTen, vaiTro, true), matKhauBam);
        return Task.FromResult(ma);
    }

    public Task CapNhatThongTinAsync(int ma, string hoTen, string vaiTro, CancellationToken ct = default) =>
        Sua(ma, x => x with { NguoiDung = x.NguoiDung with { HoTen = hoTen, VaiTro = vaiTro } });

    public Task DatTrangThaiAsync(int ma, bool hoatDong, CancellationToken ct = default) =>
        Sua(ma, x => x with { NguoiDung = x.NguoiDung with { TrangThai = hoatDong } });

    public Task DoiMatKhauAsync(int ma, string matKhauBam, CancellationToken ct = default) =>
        Sua(ma, x => x with { MatKhauBam = matKhauBam });

    public Task<int> DemVaKhoaQuanTriHoatDongAsync(CancellationToken ct = default) => Task.FromResult(
        _bang.Values.Count(x => x.NguoiDung is { VaiTro: "QuanTriHeThong", TrangThai: true }));

    private Task Sua(int ma, Func<NguoiDungKemMatKhau, NguoiDungKemMatKhau> doi)
    {
        _bang[ma] = doi(_bang[ma]);
        return Task.CompletedTask;
    }
}

internal sealed class KhoThamSoGia : IThamSoRepository
{
    public Dictionary<string, int> GiaTri { get; } = new()
    {
        [TenThamSo.RateLimitTaiKhoanMoiPhut] = 20,
        [TenThamSo.RateLimitIPMoiPhut] = 60,
    };

    public Task<int?> LayGiaTriAsync(string tenThamSo, CancellationToken ct = default) =>
        Task.FromResult(GiaTri.TryGetValue(tenThamSo, out var v) ? v : (int?)null);

    public Task<int?> KhoaGiaTriAsync(string tenThamSo, CancellationToken ct = default) =>
        LayGiaTriAsync(tenThamSo, ct);
}

internal sealed class KhoNhatKyGia : INhatKyRepository
{
    public List<BanGhiNhatKy> Dong { get; } = [];

    public Task ThemAsync(BanGhiNhatKy banGhi, CancellationToken ct = default)
    {
        Dong.Add(banGhi);
        return Task.CompletedTask;
    }
}
