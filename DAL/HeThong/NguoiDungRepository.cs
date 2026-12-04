using System.Data;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.HeThong;
using AirlineBooking.Common.Loi;
using AirlineBooking.DAL.Data;
using Microsoft.Data.SqlClient;

namespace AirlineBooking.DAL.HeThong;

public sealed class NguoiDungRepository(IDbSession session) : INguoiDungRepository
{
    private const string Cot = "MaNguoiDung, TenDangNhap, HoTen, VaiTro, TrangThai, MatKhauBam";

    public async Task<NguoiDungKemMatKhau?> TimTheoTenAsync(string tenDangNhap, CancellationToken ct = default)
    {
        await using var cmd = await session.CreateCommandAsync(
            $"SELECT {Cot} FROM NGUOIDUNG WHERE TenDangNhap = @Ten;", ct);
        cmd.Parameters.Add("@Ten", SqlDbType.VarChar, 50).Value = tenDangNhap;
        return await DocMotAsync(cmd, ct);
    }

    public async Task<NguoiDungKemMatKhau?> TimTheoMaAsync(
        int maNguoiDung, bool khoaDeSua = false, CancellationToken ct = default)
    {
        var goiY = khoaDeSua ? " WITH (UPDLOCK, HOLDLOCK)" : "";
        await using var cmd = await session.CreateCommandAsync(
            $"SELECT {Cot} FROM NGUOIDUNG{goiY} WHERE MaNguoiDung = @Ma;", ct);
        cmd.Parameters.Add("@Ma", SqlDbType.Int).Value = maNguoiDung;
        return await DocMotAsync(cmd, ct);
    }

    public async Task<IReadOnlyList<NguoiDung>> DanhSachAsync(CancellationToken ct = default)
    {
        await using var cmd = await session.CreateCommandAsync(
            $"SELECT {Cot} FROM NGUOIDUNG ORDER BY TenDangNhap;", ct);
        await using var doc = await cmd.ExecuteReaderAsync(ct);
        var ketQua = new List<NguoiDung>();
        while (await doc.ReadAsync(ct))
        {
            ketQua.Add(AnhXa(doc).NguoiDung);
        }

        return ketQua;
    }

    public async Task<int> ThemAsync(
        string tenDangNhap, string matKhauBam, string hoTen, string vaiTro, CancellationToken ct = default)
    {
        await using var cmd = await session.CreateCommandAsync(
            """
            INSERT INTO NGUOIDUNG (TenDangNhap, MatKhauBam, HoTen, VaiTro, TrangThai)
            OUTPUT INSERTED.MaNguoiDung
            VALUES (@Ten, @Bam, @HoTen, @VaiTro, 1);
            """, ct);
        cmd.Parameters.Add("@Ten", SqlDbType.VarChar, 50).Value = tenDangNhap;
        cmd.Parameters.Add("@Bam", SqlDbType.VarChar, 255).Value = matKhauBam;
        cmd.Parameters.Add("@HoTen", SqlDbType.NVarChar, 100).Value = hoTen;
        cmd.Parameters.Add("@VaiTro", SqlDbType.NVarChar, 30).Value = vaiTro;
        try
        {
            return (int)(await cmd.ExecuteScalarAsync(ct))!;
        }
        catch (SqlException e) when (e.Number is 2601 or 2627)
        {
            throw new XungDotException("Tên đăng nhập đã tồn tại.");
        }
    }

    public async Task CapNhatThongTinAsync(
        int maNguoiDung, string hoTen, string vaiTro, CancellationToken ct = default)
    {
        await using var cmd = await session.CreateCommandAsync(
            "UPDATE NGUOIDUNG SET HoTen = @HoTen, VaiTro = @VaiTro WHERE MaNguoiDung = @Ma;", ct);
        cmd.Parameters.Add("@Ma", SqlDbType.Int).Value = maNguoiDung;
        cmd.Parameters.Add("@HoTen", SqlDbType.NVarChar, 100).Value = hoTen;
        cmd.Parameters.Add("@VaiTro", SqlDbType.NVarChar, 30).Value = vaiTro;
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task DatTrangThaiAsync(int maNguoiDung, bool hoatDong, CancellationToken ct = default)
    {
        await using var cmd = await session.CreateCommandAsync(
            "UPDATE NGUOIDUNG SET TrangThai = @TrangThai WHERE MaNguoiDung = @Ma;", ct);
        cmd.Parameters.Add("@Ma", SqlDbType.Int).Value = maNguoiDung;
        cmd.Parameters.Add("@TrangThai", SqlDbType.Bit).Value = hoatDong;
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task DoiMatKhauAsync(int maNguoiDung, string matKhauBam, CancellationToken ct = default)
    {
        await using var cmd = await session.CreateCommandAsync(
            "UPDATE NGUOIDUNG SET MatKhauBam = @Bam WHERE MaNguoiDung = @Ma;", ct);
        cmd.Parameters.Add("@Ma", SqlDbType.Int).Value = maNguoiDung;
        cmd.Parameters.Add("@Bam", SqlDbType.VarChar, 255).Value = matKhauBam;
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<int> DemVaKhoaQuanTriHoatDongAsync(CancellationToken ct = default)
    {
        await using var cmd = await session.CreateCommandAsync(
            "SELECT COUNT(*) FROM NGUOIDUNG WITH (UPDLOCK, HOLDLOCK) WHERE VaiTro = @VaiTro AND TrangThai = 1;", ct);
        cmd.Parameters.Add("@VaiTro", SqlDbType.NVarChar, 30).Value = VaiTro.QuanTriHeThong;
        return (int)(await cmd.ExecuteScalarAsync(ct))!;
    }

    private static async Task<NguoiDungKemMatKhau?> DocMotAsync(SqlCommand cmd, CancellationToken ct)
    {
        await using var doc = await cmd.ExecuteReaderAsync(ct);
        return await doc.ReadAsync(ct) ? AnhXa(doc) : null;
    }

    private static NguoiDungKemMatKhau AnhXa(SqlDataReader doc) => new(
        new NguoiDung(doc.GetInt32(0), doc.GetString(1), doc.GetString(2), doc.GetString(3), doc.GetBoolean(4)),
        doc.GetString(5));
}
