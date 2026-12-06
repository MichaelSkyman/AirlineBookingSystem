using System.Data;
using System.Globalization;
using AirlineBooking.Common.HangSo;
using AirlineBooking.DAL.Data;

namespace AirlineBooking.DAL.GiaoDich;

internal static class MaChungTuSql
{
    internal static Task<(string Ma, DateTime ThoiDiem)> CapMaVeAsync(
        IDbSession session, DateTime thoiDiemUtc7, CancellationToken ct) => CapAsync(
        session, HangSoChung.TienToMa.Ve, thoiDiemUtc7,
        "SELECT TOP (1) MaVe FROM VE WHERE MaVe BETWEEN @MaDau AND @MaCuoi ORDER BY MaVe DESC;", ct);

    internal static Task<(string Ma, DateTime ThoiDiem)> CapMaPhieuAsync(
        IDbSession session, DateTime thoiDiemUtc7, CancellationToken ct) => CapAsync(
        session, HangSoChung.TienToMa.PhieuDatCho, thoiDiemUtc7,
        "SELECT TOP (1) MaPhieuDat FROM PHIEUDATCHO WHERE MaPhieuDat BETWEEN @MaDau AND @MaCuoi ORDER BY MaPhieuDat DESC;", ct);

    private static async Task<(string Ma, DateTime ThoiDiem)> CapAsync(
        IDbSession session, string tienTo, DateTime thoiDiemUtc7, string sql, CancellationToken ct)
    {
        session.YeuCauGiaoDich();

        // DATETIME2(0) làm tròn phần lẻ. Cắt phần lẻ để ngày trên chứng từ và ngày trong mã luôn khớp.
        var thoiDiem = new DateTime(thoiDiemUtc7.Ticks - thoiDiemUtc7.Ticks % TimeSpan.TicksPerSecond);
        var tienToNgay = tienTo + thoiDiem.ToString("yyyyMMdd", CultureInfo.InvariantCulture);

        await using var khoa = await session.CreateCommandAsync(
            """
            DECLARE @KetQua int;
            EXEC @KetQua = sys.sp_getapplock
                @Resource = @TaiNguyen, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = @ChoMs;
            SELECT @KetQua;
            """, ct);
        khoa.Parameters.Add("@TaiNguyen", SqlDbType.NVarChar, 255).Value = "AirlineBooking:MaChungTu:" + tienToNgay;
        khoa.Parameters.Add("@ChoMs", SqlDbType.Int).Value = 10_000;
        var ketQua = (int)(await khoa.ExecuteScalarAsync(ct))!;
        if (ketQua < 0)
        {
            ct.ThrowIfCancellationRequested();
            throw ketQua == -1
                ? new TimeoutException("Hết thời gian chờ khóa cấp mã chứng từ.")
                : new InvalidOperationException($"SQL Server không cấp được khóa mã chứng từ (mã {ketQua}).");
        }

        await using var doc = await session.CreateCommandAsync(sql, ct);
        doc.Parameters.Add("@MaDau", SqlDbType.VarChar, 15).Value = tienToNgay + "00000";
        doc.Parameters.Add("@MaCuoi", SqlDbType.VarChar, 15).Value = tienToNgay + "99999";
        var maCuoi = await doc.ExecuteScalarAsync(ct) as string;
        var so = maCuoi is null ? 1 : int.Parse(maCuoi.AsSpan(tienToNgay.Length), CultureInfo.InvariantCulture) + 1;
        if (so > 99_999)
        {
            throw new InvalidOperationException($"Đã hết dải mã chứng từ {tienToNgay}.");
        }

        return (tienToNgay + so.ToString("D5", CultureInfo.InvariantCulture), thoiDiem);
    }
}
