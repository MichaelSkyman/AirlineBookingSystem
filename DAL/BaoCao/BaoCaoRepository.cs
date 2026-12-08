using System.Data;
using AirlineBooking.Common.HangSo;
using AirlineBooking.DAL.Data;

namespace AirlineBooking.DAL.BaoCao;

public sealed class BaoCaoRepository(IDbSession session) : IBaoCaoRepository
{
    public async Task<IReadOnlyList<DuLieuBaoCaoThang>> LayBaoCaoThangAsync(
        int thang,
        int nam,
        CancellationToken ct = default)
    {
        var dauThang = new DateTime(nam, thang, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var dauThangSau = dauThang.AddMonths(1);

        const string sql =
            """
            SELECT
                cb.MaChuyenBay,
                COUNT(v.MaVe) AS SoVe,
                ISNULL(SUM(v.GiaTien), 0) AS DoanhThu
            FROM CHUYENBAY cb
            LEFT JOIN VE v ON v.MaChuyenBay = cb.MaChuyenBay
            WHERE cb.DaXoa = 0
              AND cb.NgayGioKhoiHanh >= @DauThang
              AND cb.NgayGioKhoiHanh < @DauThangSau
            GROUP BY cb.MaChuyenBay, cb.NgayGioKhoiHanh
            ORDER BY cb.NgayGioKhoiHanh ASC, cb.MaChuyenBay ASC;
            """;

        await using var cmd = await session.CreateCommandAsync(sql, ct);
        cmd.CommandTimeout = HangSoChung.TraCuu.ThoiGianChoTruyVanGiay;
        cmd.Parameters.Add("@DauThang", SqlDbType.DateTime2).Value = dauThang;
        cmd.Parameters.Add("@DauThangSau", SqlDbType.DateTime2).Value = dauThangSau;

        await using var doc = await cmd.ExecuteReaderAsync(ct);
        var ketQua = new List<DuLieuBaoCaoThang>();
        while (await doc.ReadAsync(ct))
        {
            ketQua.Add(new DuLieuBaoCaoThang(
                doc.GetString(0),
                doc.GetInt32(1),
                doc.GetDecimal(2)));
        }

        return ketQua;
    }

    public async Task<IReadOnlyList<DuLieuBaoCaoNam>> LayBaoCaoNamAsync(
        int nam,
        CancellationToken ct = default)
    {
        var dauNam = new DateTime(nam, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var dauNamSau = dauNam.AddYears(1);

        const string sql =
            """
            SELECT
                MONTH(cb.NgayGioKhoiHanh) AS Thang,
                COUNT(DISTINCT cb.MaChuyenBay) AS SoChuyenBay,
                ISNULL(SUM(v.GiaTien), 0) AS DoanhThu
            FROM CHUYENBAY cb
            LEFT JOIN VE v ON v.MaChuyenBay = cb.MaChuyenBay
            WHERE cb.DaXoa = 0
              AND cb.NgayGioKhoiHanh >= @DauNam
              AND cb.NgayGioKhoiHanh < @DauNamSau
            GROUP BY MONTH(cb.NgayGioKhoiHanh)
            ORDER BY Thang ASC;
            """;

        await using var cmd = await session.CreateCommandAsync(sql, ct);
        cmd.CommandTimeout = HangSoChung.TraCuu.ThoiGianChoTruyVanGiay;
        cmd.Parameters.Add("@DauNam", SqlDbType.DateTime2).Value = dauNam;
        cmd.Parameters.Add("@DauNamSau", SqlDbType.DateTime2).Value = dauNamSau;

        await using var doc = await cmd.ExecuteReaderAsync(ct);
        var ketQua = new List<DuLieuBaoCaoNam>();
        while (await doc.ReadAsync(ct))
        {
            ketQua.Add(new DuLieuBaoCaoNam(
                doc.GetInt32(0),
                doc.GetInt32(1),
                doc.GetDecimal(2)));
        }

        return ketQua;
    }
}
