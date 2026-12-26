using System.Data;
using System.Net;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.Enums;
using AirlineBooking.Common.HeThong;
using AirlineBooking.DAL.Data;
using AirlineBooking.DAL.GiaoDich;
using AirlineBooking.Tests.DAL;
using static AirlineBooking.Tests.Http.GiaoDichHttpFixture;

namespace AirlineBooking.Tests.Http;

public sealed class HuyPhieuQuaHanHttpTests(GiaoDichHttpFixture fixture) : IClassFixture<GiaoDichHttpFixture>
{
    [DbFact]
    public async Task QuetPhieuQuaHan_PhanQuyen_GhiDungNguoiQuetVaKhongHoanGheHaiLan()
    {
        const string url = "/huy-phieu-qua-han/quet";
        var cap = await fixture.TaoCapAsync(1);
        await using var phien = fixture.TaoPhien();
        var khoPhieu = new PhieuDatChoRepository(phien);
        var khoGhe = new SucChuaRepository(phien);
        var phieu = await phien.ExecuteInTransactionAsync(async ct =>
        {
            await using var cmd = await phien.CreateCommandAsync(
                "UPDATE CHUYENBAY SET NgayGioKhoiHanh = DATEADD(day, -2, SYSUTCDATETIME()) WHERE MaChuyenBay = @Ma;", ct);
            cmd.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = cap.MaChuyenBay;
            Assert.Equal(1, await cmd.ExecuteNonQueryAsync(ct));
            return await khoPhieu.ThemAsync(cap, DateTime.UtcNow.AddHours(7).AddDays(-3), ct);
        });

        var (nhanVien, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using var clientNhanVien = nhanVien;
        var giaoDienNhanVien = await clientNhanVien.GetStringAsync("/");
        Assert.DoesNotContain(url, giaoDienNhanVien);
        using var tuChoi = await GuiFormAsync(clientNhanVien, url, Token(giaoDienNhanVien), new());
        Assert.Equal(HttpStatusCode.Forbidden, tuChoi.StatusCode);
        Assert.Equal(TrangThaiPhieuDat.DangCho, (await khoPhieu.LayAsync(phieu.MaPhieuDat))?.TrangThai);
        Assert.Equal(0L, (await khoGhe.DocAsync(cap.MaChuyenBay, cap.MaHangVe))?.SoGheTrong);

        var (quanTri, _) = await fixture.DangNhapAsync(VaiTro.QuanTriHeThong);
        using var clientQuanTri = quanTri;
        Assert.Contains(url, await clientQuanTri.GetStringAsync("/"));

        var (quanLy, actor) = await fixture.DangNhapAsync(VaiTro.QuanLy);
        using var clientQuanLy = quanLy;
        var giaoDienQuanLy = await clientQuanLy.GetStringAsync("/");
        Assert.Contains(url, giaoDienQuanLy);
        using var quet = await GuiFormAsync(clientQuanLy, url, Token(giaoDienQuanLy), new());
        Assert.Equal(HttpStatusCode.Found, quet.StatusCode);
        var daQuet = WebUtility.HtmlDecode(await clientQuanLy.GetStringAsync("/"));
        Assert.Contains("Đã hủy 1 phiếu đặt chỗ quá hạn.", daQuet);
        Assert.Equal(TrangThaiPhieuDat.DaHuy, (await khoPhieu.LayAsync(phieu.MaPhieuDat))?.TrangThai);
        Assert.Equal(1L, (await khoGhe.DocAsync(cap.MaChuyenBay, cap.MaHangVe))?.SoGheTrong);

        using var quetLap = await GuiFormAsync(clientQuanLy, url, Token(daQuet), new());
        Assert.Equal(HttpStatusCode.Found, quetLap.StatusCode);
        Assert.Contains("Không có phiếu đặt chỗ quá hạn cần hủy.",
            WebUtility.HtmlDecode(await clientQuanLy.GetStringAsync("/")));
        Assert.Equal(1L, (await khoGhe.DocAsync(cap.MaChuyenBay, cap.MaHangVe))?.SoGheTrong);

        await using var docAudit = await phien.CreateCommandAsync(
            "SELECT MaNguoiDung FROM NHATKY WHERE DoiTuong = @DoiTuong AND HanhDong = @HanhDong;");
        docAudit.Parameters.Add("@DoiTuong", SqlDbType.NVarChar, 100).Value = $"PHIEUDATCHO {phieu.MaPhieuDat}";
        docAudit.Parameters.Add("@HanhDong", SqlDbType.NVarChar, 100).Value = HanhDong.HuyPhieuQuaHan;
        await using var audit = await docAudit.ExecuteReaderAsync();
        Assert.True(await audit.ReadAsync());
        Assert.Equal(actor, audit.GetInt32(0));
        Assert.False(await audit.ReadAsync());
    }
}
