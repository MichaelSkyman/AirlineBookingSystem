using System.Data;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Enums;
using AirlineBooking.Common.HangSo;
using AirlineBooking.Common.HeThong;
using AirlineBooking.DAL.Data;
using Microsoft.Data.SqlClient;

namespace AirlineBooking.DAL.GiaoDich;

public sealed record PhanBo(ChuyenBayDto Chuyen, IReadOnlyList<SucChuaGiaoDich> CacHang)
{
    public string? TenSanBayDi { get; init; }
    public string? TenSanBayDen { get; init; }
}
public sealed record HanPhieu(int? Dat, int? Huy);

public interface IPhanBoRepository
{
    Task<IReadOnlyDictionary<string, PhanBo>> DocAsync(IReadOnlyList<string> ma, CancellationToken ct);
    Task<(ChuyenBayDto Chuyen, string? TenHang)?> DocLichVeAsync(string ma, string hang, CancellationToken ct);
    Task<int?> DocSoNgayHuyDeInAsync(CancellationToken ct);
    Task<HanPhieu> DocHanAsync(CancellationToken ct);
}

public sealed class PhanBoRepository(IDbSession session) : IPhanBoRepository
{
    private const int ThoiGianChoBanInGiay = 2;

    public async Task<IReadOnlyDictionary<string, PhanBo>> DocAsync(IReadOnlyList<string> ma, CancellationToken ct)
    {
        var ds = new Dictionary<string, PhanBo>(StringComparer.OrdinalIgnoreCase);
        if (ma.Count == 0) return ds;
        if (ma.Count > HangSoChung.TraCuu.SoDongMoiTrang) throw new ArgumentOutOfRangeException(nameof(ma));

        // Chỉ tạo tên tham số theo chỉ số. Hai phép đếm độc lập, kể cả với hạng đã ngừng.
        var ten = Enumerable.Range(0, ma.Count).Select(i => $"@cb{i}").ToArray();
        await using var cmd = await session.CreateCommandAsync($"""
            SELECT cb.MaChuyenBay, cb.MaSanBayDi, cb.MaSanBayDen, cb.NgayGioKhoiHanh,
                   cb.ThoiGianBay, cb.DonGia, cb.DaXoa, h.MaHangVe, h.TenHangVe, h.TiLeDonGia,
                   h.TrangThai, ct.SoGhe,
                   ct.SoGhe - (SELECT COUNT_BIG(*) FROM VE v
                               WHERE v.MaChuyenBay = ct.MaChuyenBay AND v.MaHangVe = ct.MaHangVe)
                            - (SELECT COUNT_BIG(*) FROM PHIEUDATCHO p
                               WHERE p.MaChuyenBay = ct.MaChuyenBay AND p.MaHangVe = ct.MaHangVe
                                 AND p.TrangThai = @Cho),
                   di.TenSanBay, den.TenSanBay
            FROM CHUYENBAY cb
            INNER JOIN SANBAY di ON di.MaSanBay = cb.MaSanBayDi
            INNER JOIN SANBAY den ON den.MaSanBay = cb.MaSanBayDen
            LEFT JOIN CT_HANGVE_CHUYENBAY ct ON ct.MaChuyenBay = cb.MaChuyenBay
            LEFT JOIN HANGVE h ON h.MaHangVe = ct.MaHangVe
            WHERE cb.MaChuyenBay IN ({string.Join(", ", ten)})
            ORDER BY cb.MaChuyenBay, h.MaHangVe;
            """, ct);
        cmd.CommandTimeout = HangSoChung.TraCuu.ThoiGianChoTruyVanGiay;
        for (var i = 0; i < ma.Count; i++)
            cmd.Parameters.Add(ten[i], SqlDbType.VarChar, 10).Value = ma[i];
        cmd.Parameters.Add("@Cho", SqlDbType.TinyInt).Value = (byte)TrangThaiPhieuDat.DangCho;

        await using var r = await cmd.ExecuteReaderAsync(ct);
        Dictionary<string, List<SucChuaGiaoDich>> cacHang = new(StringComparer.OrdinalIgnoreCase);
        while (await r.ReadAsync(ct))
        {
            var id = r.GetString(0);
            if (!ds.TryGetValue(id, out var dong))
            {
                var hang = cacHang[id] = [];
                dong = new(new(id, r.GetString(1), r.GetString(2), r.GetDateTime(3), r.GetInt32(4),
                    r.GetDecimal(5), r.GetBoolean(6)), hang)
                {
                    TenSanBayDi = r.GetString(13),
                    TenSanBayDen = r.GetString(14)
                };
                ds.Add(id, dong);
            }
            if (!r.IsDBNull(7))
                cacHang[id].Add(new(dong.Chuyen, new(r.GetString(7), r.GetString(8), r.GetDecimal(9), r.GetBoolean(10)),
                    r.GetInt32(11), r.GetInt64(12)));
        }
        return ds;
    }

    public async Task<(ChuyenBayDto Chuyen, string? TenHang)?> DocLichVeAsync(
        string ma, string hang, CancellationToken ct)
    {
        // Chứng từ đã lưu chỉ cần lịch và tên hạng từ truy vấn này.
        await using var cmd = await session.CreateCommandAsync("""
            SELECT cb.MaChuyenBay, cb.MaSanBayDi, cb.MaSanBayDen, cb.NgayGioKhoiHanh,
                   cb.ThoiGianBay, cb.DonGia, cb.DaXoa, h.TenHangVe
            FROM CHUYENBAY cb
            LEFT JOIN HANGVE h ON h.MaHangVe = @Hang
            WHERE cb.MaChuyenBay = @Ma;
            """, ct);
        cmd.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = ma;
        cmd.Parameters.Add("@Hang", SqlDbType.VarChar, 10).Value = hang;
        // Giới hạn thời gian chờ dữ liệu bổ sung để quầy vẫn in được vé đã lưu.
        cmd.CommandTimeout = ThoiGianChoBanInGiay;
        try
        {
            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (!await r.ReadAsync(ct)) return null;
            var chuyen = new ChuyenBayDto(r.GetString(0), r.GetString(1), r.GetString(2), r.GetDateTime(3),
                r.GetInt32(4), r.GetDecimal(5), r.GetBoolean(6));
            return (chuyen, r.IsDBNull(7) ? null : r.GetString(7));
        }
        catch (SqlException loi) when (loi.Number is -2 or 1205 or 1222)
        {
            ct.ThrowIfCancellationRequested();
            return null;
        }
    }

    public async Task<int?> DocSoNgayHuyDeInAsync(CancellationToken ct)
    {
        await using var cmd = await session.CreateCommandAsync(
            "SELECT GiaTri FROM THAMSO WHERE TenThamSo = @Huy;", ct);
        cmd.Parameters.Add("@Huy", SqlDbType.VarChar, 50).Value = TenThamSo.SoNgayHuyPhieuTruocKhoiHanh;
        cmd.CommandTimeout = ThoiGianChoBanInGiay;
        try
        {
            return await cmd.ExecuteScalarAsync(ct) is int soNgay ? soNgay : null;
        }
        catch (SqlException loi) when (loi.Number is -2 or 1205 or 1222)
        {
            ct.ThrowIfCancellationRequested();
            return null;
        }
    }

    public async Task<HanPhieu> DocHanAsync(CancellationToken ct)
    {
        // HOLDLOCK giữ cả hai khóa tới cuối câu SELECT tự commit. Không mở transaction qua các bước UI.
        await using var cmd = await session.CreateCommandAsync("""
            SELECT MAX(CASE WHEN TenThamSo = @Dat THEN GiaTri END),
                   MAX(CASE WHEN TenThamSo = @Huy THEN GiaTri END)
            FROM THAMSO WITH (HOLDLOCK)
            WHERE TenThamSo IN (@Dat, @Huy);
            """, ct);
        cmd.CommandTimeout = HangSoChung.TraCuu.ThoiGianChoTruyVanGiay;
        cmd.Parameters.Add("@Dat", SqlDbType.VarChar, 50).Value = TenThamSo.SoNgayDatVeTruocToiThieu;
        cmd.Parameters.Add("@Huy", SqlDbType.VarChar, 50).Value = TenThamSo.SoNgayHuyPhieuTruocKhoiHanh;
        await using var r = await cmd.ExecuteReaderAsync(ct);
        await r.ReadAsync(ct);
        return new(r.IsDBNull(0) ? null : r.GetInt32(0), r.IsDBNull(1) ? null : r.GetInt32(1));
    }
}
