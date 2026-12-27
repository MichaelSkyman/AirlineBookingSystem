using System.Data;
using System.Text.RegularExpressions;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.HangSo;
using AirlineBooking.DAL.Data;
using AirlineBooking.DAL.GiaoDich;
using Microsoft.Data.SqlClient;

namespace AirlineBooking.Tests.DAL;

public sealed class GiaoDichSqlFixture : IAsyncLifetime
{
    private readonly string _tenDb = "AirlineBookingTv4Test_" + Guid.NewGuid().ToString("N");
    private string? _chuoiKetNoiQuanTri;
    private string? _chuoiKetNoi;
    private int _id;
    private DateTime _tao;
    private int _maNguoiDung;

    public async Task InitializeAsync()
    {
        var cauHinh = Environment.GetEnvironmentVariable(DbFactAttribute.TenBien);
        if (string.IsNullOrWhiteSpace(cauHinh))
        {
            return;
        }

        var chuoi = DichThu.KiemTra(cauHinh, Environment.GetEnvironmentVariable("AIRLINE_TEST_RUN"),
            Environment.GetEnvironmentVariable("AIRLINE_TEST_SERVER"));
        _chuoiKetNoiQuanTri = chuoi.ConnectionString;
        await DoiDbAsync("DECLARE @Sql nvarchar(256) = N'CREATE DATABASE ' + QUOTENAME(@Ten); EXEC (@Sql);");
        chuoi.ApplicationName = $"TV4Fixture:{_tenDb}:{_id}:{_tao.Ticks}";
        chuoi.InitialCatalog = _tenDb;
        _chuoiKetNoi = chuoi.ConnectionString;

        try
        {
            await using var phien = TaoPhien();
            foreach (var script in new[] { "01_schema.sql", "04_job_huy_phieu.sql" })
            {
                var sql = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Fixtures", script));
                foreach (var batch in Regex.Split(sql, @"^\s*GO[ \t]*\r?$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
                {
                    if (!string.IsNullOrWhiteSpace(batch))
                    {
                        await using var lenh = await phien.CreateCommandAsync(batch);
                        await lenh.ExecuteNonQueryAsync();
                    }
                }
            }

            await using var duLieu = await phien.CreateCommandAsync(
                """
                INSERT INTO SANBAY (MaSanBay, TenSanBay, ThanhPho)
                VALUES ('TVD', N'Sân bay kiểm thử đi', N'Đi'), ('TVA', N'Sân bay kiểm thử đến', N'Đến');
                INSERT INTO NGUOIDUNG (TenDangNhap, MatKhauBam, HoTen, VaiTro)
                OUTPUT INSERTED.MaNguoiDung VALUES ('tv4fixture', 'fixture', N'Fixture TV4', @VaiTro);
                """);
            duLieu.Parameters.Add("@VaiTro", SqlDbType.NVarChar, 30).Value = VaiTro.NhanVienBanVe;
            _maNguoiDung = (int)(await duLieu.ExecuteScalarAsync())!;
        }
        catch
        {
            await DisposeAsync();
            throw;
        }
    }

    internal string ChuoiKetNoi => _chuoiKetNoi ?? throw new InvalidOperationException("Chưa tạo database kiểm thử TV4.");

    public DbSession TaoPhien() => new(ChuoiKetNoi);

    public async Task<DuLieuChungTu> TaoCapAsync(int soGhe)
    {
        var maChuyenBay = ("TV4" + Guid.NewGuid().ToString("N")[..7]).ToUpperInvariant();
        var duLieu = new DuLieuChungTu(maChuyenBay, HangSoChung.HangVeMacDinh.Hang1,
            new HanhKhachDto("Nguyễn Ánh", "012345678901", "0123456789"), 123_456m, _maNguoiDung);
        await using var phien = TaoPhien();
        await phien.ExecuteInTransactionAsync(async ct =>
        {
            await using var cmd = await phien.CreateCommandAsync(
                """
                INSERT INTO CHUYENBAY (MaChuyenBay, MaSanBayDi, MaSanBayDen, NgayGioKhoiHanh, ThoiGianBay, DonGia)
                VALUES (@Ma, 'TVD', 'TVA', @Gio, 90, 120000);
                INSERT INTO CT_HANGVE_CHUYENBAY (MaChuyenBay, MaHangVe, SoGhe) VALUES (@Ma, @Hang, @SoGhe);
                """, ct);
            cmd.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = duLieu.MaChuyenBay;
            cmd.Parameters.Add("@Hang", SqlDbType.VarChar, 10).Value = duLieu.MaHangVe;
            cmd.Parameters.Add("@Gio", SqlDbType.DateTime2).Value = new DateTime(2060, 1, 1, 8, 0, 0);
            cmd.Parameters.Add("@SoGhe", SqlDbType.Int).Value = soGhe;
            await cmd.ExecuteNonQueryAsync(ct);
        });
        return duLieu;
    }

    public async Task DisposeAsync()
    {
        if (_id > 4)
        {
            await DoiDbAsync("DECLARE @Sql nvarchar(256) = N'DROP DATABASE ' + QUOTENAME(@Ten); EXEC (@Sql);");
            _id = 0;
        }
    }

    private async Task DoiDbAsync(string sql)
    {
        await using var admin = new SqlConnection(_chuoiKetNoiQuanTri!);
        await admin.OpenAsync();
        await using var cmd = admin.CreateCommand();
        cmd.CommandText = "SELECT CONVERT(nvarchar(128),SERVERPROPERTY('ServerName')), DB_NAME()";
        await using (var r = await cmd.ExecuteReaderAsync())
        {
            if (!await r.ReadAsync() || r.GetString(1) != "master" ||
                !string.Equals(r.GetString(0), Environment.GetEnvironmentVariable("AIRLINE_TEST_INSTANCE"), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Sai instance thử nghiệm.");
        }
        cmd.Parameters.Add("@Ten", SqlDbType.NVarChar, 128).Value = _tenDb;
        if (_id == 0)
        {
            cmd.CommandText = sql;
            await cmd.ExecuteNonQueryAsync();
            cmd.CommandText = "SELECT database_id,create_date FROM sys.databases WHERE name=@Ten AND database_id>4";
            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync()) throw new InvalidOperationException("Không xác minh được DB vừa cấp.");
            _tao = reader.GetDateTime(1);
            _id = reader.GetInt32(0);
        }
        else
        {
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = _id;
            cmd.Parameters.Add("@Tao", SqlDbType.DateTime).Value = _tao;
            cmd.CommandText = "IF NOT EXISTS (SELECT 1 FROM sys.databases WHERE name=@Ten AND database_id=@Id AND create_date=@Tao AND database_id>4) THROW 51000, N'Sai DB', 1; " + sql;
            await cmd.ExecuteNonQueryAsync();
        }
    }
}
