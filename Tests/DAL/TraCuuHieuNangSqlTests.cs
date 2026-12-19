using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using AirlineBooking.DAL.TraCuu;

namespace AirlineBooking.Tests.DAL;

public sealed class TraCuuHieuNangSqlTests(GiaoDichSqlFixture db) : IClassFixture<GiaoDichSqlFixture>
{
    [DbFact]
    public async Task DuTamIndex_TraCuu10000ChuyenDuoi2Giay_VaThuExecutionPlan()
    {
        await using var phien = db.TaoPhien();
        await using (var cmd = await phien.CreateCommandAsync("""
            INSERT INTO CHUYENBAY (MaChuyenBay, MaSanBayDi, MaSanBayDen, NgayGioKhoiHanh, ThoiGianBay, DonGia)
            SELECT 'PE' + RIGHT('00000000' + CAST(n AS VARCHAR(8)), 8), 'TVD', 'TVA',
                   DATEADD(day, n % 365, CAST('2034-01-01' AS DATETIME2)), 90, 1000000
            FROM (SELECT TOP (10000) ROW_NUMBER() OVER (ORDER BY a.object_id, b.object_id) n
                  FROM sys.objects a CROSS JOIN sys.objects b) x;
            INSERT INTO CT_HANGVE_CHUYENBAY (MaChuyenBay, MaHangVe, SoGhe)
            SELECT MaChuyenBay, 'HV1', 10 FROM CHUYENBAY;
            DECLARE @nd INT = (SELECT TOP 1 MaNguoiDung FROM NGUOIDUNG);
            INSERT INTO VE (MaVe, MaChuyenBay, MaHangVe, HoTenHanhKhach, CMND, DienThoai, GiaTien, MaNguoiDung)
            SELECT 'VE20340101' + RIGHT('00000' + CAST(ROW_NUMBER() OVER (ORDER BY cb.MaChuyenBay, x.n) AS VARCHAR(5)), 5),
                   cb.MaChuyenBay, 'HV1', N'Khách kiểm thử', '012345678', '0900000001', 1050000, @nd
            FROM CHUYENBAY cb CROSS JOIN (VALUES (1), (2)) x(n);
            INSERT INTO PHIEUDATCHO (MaPhieuDat, MaChuyenBay, MaHangVe, HoTenHanhKhach, CMND, DienThoai, GiaTien, TrangThai, MaNguoiDung)
            SELECT 'PD20340101' + RIGHT('00000' + CAST(ROW_NUMBER() OVER (ORDER BY MaChuyenBay) AS VARCHAR(5)), 5),
                   MaChuyenBay, 'HV1', N'Khách đặt', '012345679', '0900000002', 1050000, 1, @nd
            FROM CHUYENBAY;
            UPDATE STATISTICS CHUYENBAY WITH FULLSCAN;
            UPDATE STATISTICS CT_HANGVE_CHUYENBAY WITH FULLSCAN;
            UPDATE STATISTICS VE WITH FULLSCAN;
            UPDATE STATISTICS PHIEUDATCHO WITH FULLSCAN;
            """))
            await cmd.ExecuteNonQueryAsync();

        await using (var cmd = await phien.CreateCommandAsync("""
            SELECT COUNT(*) FROM sys.indexes WHERE name IN (
                'UX_VE_MaPhieuDat', 'IX_CHUYENBAY_TraCuu', 'IX_CHUYENBAY_KhoiHanh',
                'IX_VE_ChuyenBay_HangVe', 'IX_PHIEUDATCHO_ChuyenBay_HangVe_TrangThai',
                'IX_PHIEUDATCHO_TrangThai_ChuyenBay', 'IX_PHIEUDATCHO_TimKiem_CMND_SDT', 'IX_NHATKY_ThoiDiem')
                AND is_disabled = 0;
            """))
            Assert.Equal(8, (int)(await cmd.ExecuteScalarAsync())!);

        var thoiGian = Stopwatch.StartNew();
        var ketQua = await new TraCuuRepository(phien).TraCuuChuyenBayAsync(new(
            MaSanBayDi: "TVD", MaSanBayDen: "TVA", TuNgay: new(2034, 1, 1), DenNgay: new(2034, 1, 31),
            MaHangVe: "HV1"));
        thoiGian.Stop();
        Assert.Equal(20, ketQua.DanhSach.Count);
        Assert.All(ketQua.DanhSach, x => Assert.Equal(7, x.SoGheTrong));
        Assert.True(ketQua.TongSoDong > 800);
        Assert.True(thoiGian.Elapsed < TimeSpan.FromSeconds(2), $"PE-1: {thoiGian.Elapsed.TotalMilliseconds:F0} ms trên 10.000 chuyến.");

        var script = (await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Fixtures", "kiem_tra_index_plan.sql")))
            .Replace("'SGN'", "'TVD'").Replace("'HAN'", "'TVA'")
            .Replace("2026-12-01", "2034-01-01").Replace("2027-01-01", "2034-02-01");
        var bangChung = new StringBuilder($"PE-1: {thoiGian.Elapsed.TotalMilliseconds:F0} ms; 10000 chuyen; 20000 ve; 10000 phieu; {ketQua.TongSoDong} ket qua; 20 dong/trang.\n");
        foreach (var batch in Regex.Split(script, @"^\s*GO[ \t]*\r?$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(batch)) continue;
            await using var cmd = await phien.CreateCommandAsync(batch);
            await using var doc = await cmd.ExecuteReaderAsync();
            do
            {
                while (await doc.ReadAsync())
                    if (doc.FieldCount > 0) bangChung.AppendLine(doc.GetValue(0).ToString());
            } while (await doc.NextResultAsync());
        }
        Assert.Contains("CHUYENBAY", bangChung.ToString());
        var thuMuc = Environment.GetEnvironmentVariable("AIRLINE_TV2_ARTIFACTS");
        if (!string.IsNullOrWhiteSpace(thuMuc))
        {
            Directory.CreateDirectory(thuMuc);
            await File.WriteAllTextAsync(Path.Combine(thuMuc, "execution-plan.txt"), bangChung.ToString());
        }
    }
}
