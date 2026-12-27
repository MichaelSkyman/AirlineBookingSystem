using System.Data;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.HangSo;
using AirlineBooking.DAL.Data;

namespace AirlineBooking.DAL.GiaoDich;

public sealed record ChuyenTimDuoc(ChuyenBayDto Chuyen, string TenDi, string TenDen);

public interface ITraChuyenRepository
{
    Task<ChuyenTimDuoc?> TimDungMaAsync(string ma, CancellationToken ct);
}

public sealed class TraChuyenRepository(IDbSession session) : ITraChuyenRepository
{
    // BM4 chưa có điều kiện mã. Tra đúng một khóa, không lọc trên trang đầu của BM4.
    public async Task<ChuyenTimDuoc?> TimDungMaAsync(string ma, CancellationToken ct)
    {
        await using var cmd = await session.CreateCommandAsync("""
            SELECT c.MaChuyenBay, c.MaSanBayDi, c.MaSanBayDen, c.NgayGioKhoiHanh,
                   c.ThoiGianBay, c.DonGia, a.TenSanBay, b.TenSanBay
            FROM CHUYENBAY c
            JOIN SANBAY a ON a.MaSanBay = c.MaSanBayDi
            JOIN SANBAY b ON b.MaSanBay = c.MaSanBayDen
            WHERE c.MaChuyenBay = @Ma AND c.DaXoa = 0;
            """, ct);
        cmd.CommandTimeout = HangSoChung.TraCuu.ThoiGianChoTruyVanGiay;
        cmd.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = ma;
        await using var r = await cmd.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct)) return null;

        return new(new(r.GetString(0), r.GetString(1), r.GetString(2), r.GetDateTime(3),
            r.GetInt32(4), r.GetDecimal(5), false), r.GetString(6), r.GetString(7));
    }
}
