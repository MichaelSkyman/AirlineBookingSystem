using System.Data;
using AirlineBooking.BLL.GiaoDich;
using AirlineBooking.BLL.HeThong;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.Loi;
using AirlineBooking.DAL.Data;
using AirlineBooking.DAL.GiaoDich;
using Microsoft.Data.SqlClient;

namespace AirlineBooking.Tests.BLL;

public sealed class HuyPhieuQuaHanServiceTests
{
    [Theory]
    [InlineData(false, 7, VaiTro.QuanLy)]
    [InlineData(true, null, VaiTro.QuanLy)]
    [InlineData(true, 7, VaiTro.NhanVienBanVe)]
    [InlineData(true, 7, VaiTro.NhanVienDieuHanh)]
    [InlineData(true, 7, null)]
    public async Task QuetAsync_ThieuQuyen_TuChoiTruocKhiGoiCoSoDuLieu(
        bool daDangNhap, int? maNguoiDung, string? vaiTro)
    {
        using var session = new PhienThu();
        var service = new HuyPhieuQuaHanService(
            new HuyPhieuQuaHanRepository(session),
            new NguoiDungThu(daDangNhap, maNguoiDung, vaiTro));

        await Assert.ThrowsAsync<KhongDuQuyenException>(
            () => service.QuetAsync(CancellationToken.None));

        Assert.Equal(0, session.SoLanTaoLenh);
    }

    [Theory]
    [InlineData(VaiTro.QuanLy)]
    [InlineData(VaiTro.QuanTriHeThong)]
    public async Task QuetAsync_CoQuyen_GoiThuTucVaTruyenLoiKetNoi(string vaiTro)
    {
        using var session = new PhienThu();
        using var huy = new CancellationTokenSource();
        var service = new HuyPhieuQuaHanService(
            new HuyPhieuQuaHanRepository(session),
            new NguoiDungThu(true, 7, vaiTro));

        var loi = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.QuetAsync(huy.Token));

        Assert.Same(session.LoiThu, loi);
        Assert.Equal(1, session.SoLanTaoLenh);
        Assert.Equal("dbo.usp_HuyPhieuQuaHan", session.TenLenh);
        Assert.Equal(huy.Token, session.TokenDaNhan);
    }

    private sealed record NguoiDungThu(bool DaDangNhap, int? MaNguoiDung, string? VaiTro) : IAuthContext
    {
        public string? TenDangNhap => null;
        public string? HoTen => null;
        public string? DiaChiIp => null;
        public bool CoVaiTro(params string[] cacVaiTro) => VaiTro is not null && cacVaiTro.Contains(VaiTro);
    }

    private sealed class PhienThu : IDbSession
    {
        public InvalidOperationException LoiThu { get; } = new("Lỗi tạo lệnh giả lập.");
        public int SoLanTaoLenh { get; private set; }
        public string? TenLenh { get; private set; }
        public CancellationToken TokenDaNhan { get; private set; }
        public bool InTransaction => false;

        public Task<SqlCommand> CreateCommandAsync(string sql, CancellationToken cancellationToken = default)
        {
            SoLanTaoLenh++;
            TenLenh = sql;
            TokenDaNhan = cancellationToken;
            return Task.FromException<SqlCommand>(LoiThu);
        }

        public Task BeginTransactionAsync(
            IsolationLevel isolationLevel = IsolationLevel.ReadCommitted,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task CommitAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task RollbackAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public void Dispose() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
