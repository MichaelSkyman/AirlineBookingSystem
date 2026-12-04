using AirlineBooking.DAL.Data;

namespace AirlineBooking.Tests.DAL;

public class DbSessionTests
{
    // Bảng tạm #t sống theo kết nối, nên test không phụ thuộc lược đồ của nhóm.
    private static async Task<DbSession> TaoPhienAsync()
    {
        var phien = new DbSession(DbFactAttribute.ChuoiKetNoi);
        await ChayAsync(phien, "CREATE TABLE #t (Id INT PRIMARY KEY);");
        return phien;
    }

    private static async Task ChayAsync(IDbSession phien, string sql)
    {
        await using var lenh = await phien.CreateCommandAsync(sql);
        await lenh.ExecuteNonQueryAsync();
    }

    private static async Task<int> DemAsync(IDbSession phien)
    {
        await using var lenh = await phien.CreateCommandAsync("SELECT COUNT(*) FROM #t;");
        return (int)(await lenh.ExecuteScalarAsync())!;
    }

    [DbFact]
    public async Task Commit_GiuDuLieu()
    {
        await using var phien = await TaoPhienAsync();

        await phien.BeginTransactionAsync();
        await ChayAsync(phien, "INSERT INTO #t VALUES (1);");
        await phien.CommitAsync();

        Assert.False(phien.InTransaction);
        Assert.Equal(1, await DemAsync(phien));
    }

    [DbFact]
    public async Task Rollback_BoDuLieu()
    {
        await using var phien = await TaoPhienAsync();

        await phien.BeginTransactionAsync();
        await ChayAsync(phien, "INSERT INTO #t VALUES (1);");
        await phien.RollbackAsync();

        Assert.Equal(0, await DemAsync(phien));
    }

    [DbFact]
    public async Task ExecuteInTransaction_CoLoiThiRollbackVaGiuLoiGoc()
    {
        await using var phien = await TaoPhienAsync();

        var loi = await Assert.ThrowsAsync<InvalidDataException>(() =>
            phien.ExecuteInTransactionAsync(async _ =>
            {
                await ChayAsync(phien, "INSERT INTO #t VALUES (1);");
                throw new InvalidDataException("lỗi giữa chừng");
            }));

        Assert.Equal("lỗi giữa chừng", loi.Message);
        Assert.False(phien.InTransaction);
        Assert.Equal(0, await DemAsync(phien));
    }

    [DbFact]
    public async Task MayChuHuyGiaoDich_KhongChoChayTiepNgoaiGiaoDich()
    {
        await using var phien = await TaoPhienAsync();
        await phien.BeginTransactionAsync();
        await ChayAsync(phien, "INSERT INTO #t VALUES (1);");

        // XACT_ABORT làm lỗi trùng khóa hủy luôn giao dịch phía máy chủ.
        await Assert.ThrowsAnyAsync<Exception>(() => ChayAsync(phien, "SET XACT_ABORT ON; INSERT INTO #t VALUES (1);"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => ChayAsync(phien, "INSERT INTO #t VALUES (2);"));
        await phien.RollbackAsync();
        Assert.Equal(0, await DemAsync(phien));
    }

    [DbFact]
    public async Task KhongHoTroGiaoDichLongNhau()
    {
        await using var phien = await TaoPhienAsync();
        await phien.BeginTransactionAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => phien.BeginTransactionAsync());
    }

    [DbFact]
    public async Task HuyPhienKhiChuaCommit_DuLieuKhongDuocLuu()
    {
        var bang = "dbsession_test_" + Guid.NewGuid().ToString("N");
        await using var kiemTra = new DbSession(DbFactAttribute.ChuoiKetNoi);
        await ChayAsync(kiemTra, $"CREATE TABLE {bang} (Id INT);");
        try
        {
            await using (var phien = new DbSession(DbFactAttribute.ChuoiKetNoi))
            {
                await phien.BeginTransactionAsync();
                await ChayAsync(phien, $"INSERT INTO {bang} VALUES (1);");
            }

            await using var lenh = await kiemTra.CreateCommandAsync($"SELECT COUNT(*) FROM {bang};");
            Assert.Equal(0, (int)(await lenh.ExecuteScalarAsync())!);
        }
        finally
        {
            await ChayAsync(kiemTra, $"DROP TABLE {bang};");
        }
    }

    [Fact]
    public async Task CommitKhiKhongCoGiaoDich_NemLoi()
    {
        await using var phien = new DbSession("Server=khong-ton-tai;Database=x;Integrated Security=True");

        await Assert.ThrowsAsync<InvalidOperationException>(() => phien.CommitAsync());
        await phien.RollbackAsync(); // không có giao dịch: không làm gì
    }
}
