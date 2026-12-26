using System.Data;
using AirlineBooking.Common.Enums;
using AirlineBooking.Common.ThoiGian;
using AirlineBooking.DAL.Data;
using AirlineBooking.DAL.GiaoDich;
using AirlineBooking.Tests.BLL;
using Microsoft.Data.SqlClient;

namespace AirlineBooking.Tests.DAL;

public sealed class GiaoDichRepositoryTests(GiaoDichSqlFixture fixture) : IClassFixture<GiaoDichSqlFixture>
{
    [DbFact]
    public async Task SucChua_MuoiGheBonVeHaiPhieuDangCho_ConBonGhe()
    {
        var duLieu = await fixture.TaoCapAsync(10);
        var capKhac = await fixture.TaoCapAsync(10);
        var ngay = new DateTime(2050, 1, 1, 9, 0, 0);
        await using var phien = fixture.TaoPhien();
        var sucChua = new SucChuaRepository(phien);
        var ve = new VeRepository(phien);
        var phieu = new PhieuDatChoRepository(phien);

        await phien.ExecuteInTransactionAsync(async ct =>
        {
            await sucChua.KhoaVaDocAsync(capKhac.MaChuyenBay, capKhac.MaHangVe, ct);
            await phieu.ThemAsync(capKhac, ngay, ct);
            await ve.ThemAsync(capKhac, null, ngay, ct);
        });
        await phien.ExecuteInTransactionAsync(async ct =>
        {
            var cap = Assert.IsType<SucChuaGiaoDich>(await sucChua.KhoaVaDocAsync(duLieu.MaChuyenBay, duLieu.MaHangVe, ct));
            Assert.Equal(duLieu.MaChuyenBay, cap.ChuyenBay.MaChuyenBay);
            Assert.Equal(120_000m, cap.ChuyenBay.DonGia);
            Assert.False(cap.ChuyenBay.DaXoa);
            Assert.Equal(duLieu.MaHangVe, cap.HangVe.MaHangVe);
            Assert.Equal(105m, cap.HangVe.TiLeDonGia);
            Assert.True(cap.HangVe.TrangThai);
            Assert.Equal(10, cap.SoGhe);
            Assert.Equal(10L, cap.SoGheTrong);

            var daHuy = await phieu.ThemAsync(duLieu, ngay, ct);
            var daXuat = await phieu.ThemAsync(duLieu, ngay, ct);
            await phieu.ThemAsync(duLieu, ngay, ct);
            await phieu.ThemAsync(duLieu, ngay, ct);
            Assert.Equal(daHuy, await phieu.LayDeSuaAsync(daHuy.MaPhieuDat, ct));
            Assert.Equal(daXuat, await phieu.LayDeSuaAsync(daXuat.MaPhieuDat, ct));

            var veXuat = await ve.ThemAsync(duLieu, daXuat.MaPhieuDat, ngay, ct);
            Assert.True(await phieu.ChuyenTuDangChoAsync(daXuat.MaPhieuDat, TrangThaiPhieuDat.DaXuatVe, ct));
            Assert.True(await phieu.ChuyenTuDangChoAsync(daHuy.MaPhieuDat, TrangThaiPhieuDat.DaHuy, ct));
            Assert.False(await phieu.ChuyenTuDangChoAsync(daHuy.MaPhieuDat, TrangThaiPhieuDat.DaXuatVe, ct));
            Assert.False(await phieu.ChuyenTuDangChoAsync(daXuat.MaPhieuDat, TrangThaiPhieuDat.DaHuy, ct));
            Assert.Equal(veXuat, await ve.LayAsync(veXuat.MaVe, ct));

            for (var i = 0; i < 3; i++)
            {
                var veMoi = await ve.ThemAsync(duLieu, null, ngay, ct);
                Assert.Equal(veMoi, await ve.LayAsync(veMoi.MaVe, ct));
            }
        });

        var ketQua = await phien.ExecuteInTransactionAsync(ct => sucChua.KhoaVaDocAsync(duLieu.MaChuyenBay, duLieu.MaHangVe, ct));
        Assert.Equal(4L, Assert.IsType<SucChuaGiaoDich>(ketQua).SoGheTrong);
        Assert.Null(await phien.ExecuteInTransactionAsync(ct => sucChua.KhoaVaDocAsync(duLieu.MaChuyenBay, "HV2", ct)));
    }

    [DbFact]
    public async Task KhoaCap_GiuToiCommitVaPhienSauDemLai()
    {
        var duLieu = await fixture.TaoCapAsync(1);
        var ngay = new DateTime(2050, 1, 2);
        await using var phienBan = fixture.TaoPhien();
        await using var phienDat = fixture.TaoPhien();
        var sachBan = new SucChuaRepository(phienBan);
        var sachDat = new SucChuaRepository(phienDat);

        await phienBan.ExecuteInTransactionAsync(async ct =>
        {
            var truocBan = await sachBan.KhoaVaDocAsync(duLieu.MaChuyenBay, duLieu.MaHangVe, ct);
            Assert.Equal(1L, Assert.IsType<SucChuaGiaoDich>(truocBan).SoGheTrong);

            var loi = await Assert.ThrowsAsync<SqlException>(() => phienDat.ExecuteInTransactionAsync(async token =>
            {
                await using var timeout = await phienDat.CreateCommandAsync("SET LOCK_TIMEOUT 500;", token);
                await timeout.ExecuteNonQueryAsync(token);
                await sachDat.KhoaVaDocAsync(duLieu.MaChuyenBay, duLieu.MaHangVe, token);
            }));
            Assert.Equal(1222, loi.Number);
            Assert.False(phienDat.InTransaction);

            await new VeRepository(phienBan).ThemAsync(duLieu, null, ngay, ct);
        });

        var sauBan = await phienDat.ExecuteInTransactionAsync(ct => sachDat.KhoaVaDocAsync(duLieu.MaChuyenBay, duLieu.MaHangVe, ct));
        Assert.Equal(0L, Assert.IsType<SucChuaGiaoDich>(sauBan).SoGheTrong);
    }

    [DbFact]
    public Task MaVe_DongThoiTrenHaiCap_KhongTrung() => KiemTraCapMaDongThoiAsync(laVe: true);

    [DbFact]
    public Task MaPhieu_DongThoiTrenHaiCap_KhongTrung() => KiemTraCapMaDongThoiAsync(laVe: false);

    [DbFact]
    public async Task MaVe_VaNgayLuu_DoiCungNhauQuaNuaDemUtc7()
    {
        var duLieu = await fixture.TaoCapAsync(3);
        var gio = new ThoiGianGia { Utc = new DateTimeOffset(2050, 1, 4, 16, 59, 59, 900, TimeSpan.Zero) };
        var dongHo = new DongHoVietNam(gio);
        await using var phien = fixture.TaoPhien();
        var sucChua = new SucChuaRepository(phien);
        var khoVe = new VeRepository(phien);

        await phien.ExecuteInTransactionAsync(async ct =>
        {
            await sucChua.KhoaVaDocAsync(duLieu.MaChuyenBay, duLieu.MaHangVe, ct);
            var truoc = await khoVe.ThemAsync(duLieu, null, dongHo.BayGio, ct);
            gio.Troi(TimeSpan.FromMilliseconds(100));
            var sau = await khoVe.ThemAsync(duLieu, null, dongHo.BayGio, ct);

            Assert.Equal("VE2050010400001", truoc.MaVe);
            Assert.Equal(new DateTime(2050, 1, 4, 23, 59, 59), truoc.NgayBan);
            Assert.Equal("VE2050010500001", sau.MaVe);
            Assert.Equal(new DateTime(2050, 1, 5), sau.NgayBan);
            Assert.Equal(truoc, await khoVe.LayAsync(truoc.MaVe, ct));
            Assert.Equal(sau, await khoVe.LayAsync(sau.MaVe, ct));
        });
    }

    [DbFact]
    public async Task MaPhieu_HauTo99999LaGioiHan()
    {
        var ngay = new DateTime(2050, 1, 6);
        var duLieu = await fixture.TaoCapAsync(3);
        await using var phien = fixture.TaoPhien();
        var sucChua = new SucChuaRepository(phien);
        var phieu = new PhieuDatChoRepository(phien);

        await phien.ExecuteInTransactionAsync(async ct =>
        {
            await sucChua.KhoaVaDocAsync(duLieu.MaChuyenBay, duLieu.MaHangVe, ct);
            await using var cmd = await phien.CreateCommandAsync(
                """
                INSERT INTO PHIEUDATCHO (MaPhieuDat, MaChuyenBay, MaHangVe, HoTenHanhKhach, CMND, DienThoai, GiaTien, NgayDat, MaNguoiDung)
                VALUES (@Ma, @Chuyen, @Hang, N'Nguyễn Ánh', '012345678', '0123456789', 123456, @Ngay, @NguoiDung);
                """, ct);
            cmd.Parameters.Add("@Ma", SqlDbType.VarChar, 15).Value = "PD2050010699998";
            cmd.Parameters.Add("@Chuyen", SqlDbType.VarChar, 10).Value = duLieu.MaChuyenBay;
            cmd.Parameters.Add("@Hang", SqlDbType.VarChar, 10).Value = duLieu.MaHangVe;
            cmd.Parameters.Add("@Ngay", SqlDbType.DateTime2).Value = ngay;
            cmd.Parameters.Add("@NguoiDung", SqlDbType.Int).Value = duLieu.MaNguoiDung;
            await cmd.ExecuteNonQueryAsync(ct);
            Assert.Equal("PD2050010699999", (await phieu.ThemAsync(duLieu, ngay, ct)).MaPhieuDat);
        });

        var loi = await Assert.ThrowsAsync<InvalidOperationException>(() => phien.ExecuteInTransactionAsync(async ct =>
        {
            await sucChua.KhoaVaDocAsync(duLieu.MaChuyenBay, duLieu.MaHangVe, ct);
            await phieu.ThemAsync(duLieu, ngay, ct);
        }));
        Assert.Contains("PD20500106", loi.Message);
        Assert.False(phien.InTransaction);
    }

    [DbFact]
    public async Task Rollback_PhuHoiTrangThaiVaKhongLuuVe()
    {
        var duLieu = await fixture.TaoCapAsync(1);
        var ngay = new DateTime(2050, 1, 7);
        await using var phien = fixture.TaoPhien();
        var sucChua = new SucChuaRepository(phien);
        var phieu = new PhieuDatChoRepository(phien);
        var ve = new VeRepository(phien);
        var daDat = await phien.ExecuteInTransactionAsync(async ct =>
        {
            await sucChua.KhoaVaDocAsync(duLieu.MaChuyenBay, duLieu.MaHangVe, ct);
            return await phieu.ThemAsync(duLieu, ngay, ct);
        });

        await Assert.ThrowsAsync<IOException>(() => phien.ExecuteInTransactionAsync(async ct =>
        {
            var cap = await sucChua.KhoaVaDocAsync(duLieu.MaChuyenBay, duLieu.MaHangVe, ct);
            Assert.Equal(0L, Assert.IsType<SucChuaGiaoDich>(cap).SoGheTrong);
            Assert.Equal(daDat, await phieu.LayDeSuaAsync(daDat.MaPhieuDat, ct));
            var daXuat = await ve.ThemAsync(duLieu, daDat.MaPhieuDat, ngay, ct);
            Assert.Equal("VE2050010700001", daXuat.MaVe);
            Assert.True(await phieu.ChuyenTuDangChoAsync(daDat.MaPhieuDat, TrangThaiPhieuDat.DaXuatVe, ct));
            throw new IOException("Lỗi sau khi lưu vé và đổi trạng thái.");
        }));

        await using var kiemTra = fixture.TaoPhien();
        Assert.Equal(daDat, await new PhieuDatChoRepository(kiemTra).LayAsync(daDat.MaPhieuDat));
        Assert.Null(await new VeRepository(kiemTra).LayAsync("VE2050010700001"));
    }

    [Fact]
    public async Task KhoaVaGhi_YeuCauTransaction()
    {
        await using var phien = new DbSession("Server=khong-ton-tai;Database=x;Integrated Security=True");
        var phieu = new PhieuDatChoRepository(phien);
        await Assert.ThrowsAsync<InvalidOperationException>(() => new SucChuaRepository(phien).KhoaVaDocAsync("TV401", "HV1"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => phieu.LayDeSuaAsync("PD2050010100001"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => phieu.ChuyenTuDangChoAsync("PD2050010100001", TrangThaiPhieuDat.DaHuy));
        await Assert.ThrowsAsync<InvalidOperationException>(() => phieu.ThemAsync(null!, new DateTime(2050, 1, 1)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => new VeRepository(phien).ThemAsync(null!, null, new DateTime(2050, 1, 1)));
    }

    [DbFact]
    public async Task DocHangConGhe_ChiTraHangKhacHoatDongConGhe()
    {
        var cap = await fixture.TaoCapAsync(1);
        await using var phien = fixture.TaoPhien();
        await phien.ExecuteInTransactionAsync(async ct =>
        {
            await using var cmd = await phien.CreateCommandAsync(
                """
                INSERT INTO CT_HANGVE_CHUYENBAY (MaChuyenBay, MaHangVe, SoGhe) VALUES (@Ma, 'HV2', 3);
                IF NOT EXISTS (SELECT 1 FROM HANGVE WHERE MaHangVe = 'HVNG')
                    INSERT INTO HANGVE (MaHangVe, TenHangVe, TiLeDonGia, TrangThai) VALUES ('HVNG', N'Ngừng bán', 90, 0);
                INSERT INTO CT_HANGVE_CHUYENBAY (MaChuyenBay, MaHangVe, SoGhe) VALUES (@Ma, 'HVNG', 5);
                """, ct);
            cmd.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = cap.MaChuyenBay;
            await cmd.ExecuteNonQueryAsync(ct);

            await new VeRepository(phien).ThemAsync(cap, null, new DateTime(2050, 1, 1), ct);
            await new PhieuDatChoRepository(phien).ThemAsync(cap with { MaHangVe = "HV2" }, new DateTime(2050, 1, 1), ct);
        });

        var goiY = await new SucChuaRepository(phien).DocHangConGheAsync(cap.MaChuyenBay, cap.MaHangVe);
        var hang = Assert.Single(goiY);
        Assert.Equal("HV2", hang.MaHangVe);
        Assert.Equal(2L, hang.SoGheTrong);
    }

    private async Task KiemTraCapMaDongThoiAsync(bool laVe)
    {
        var ngay = new DateTime(2050, 1, 3);
        var cap = new[] { await fixture.TaoCapAsync(10), await fixture.TaoCapAsync(10) };
        var batDau = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var daKhoa = new[]
        {
            new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously),
            new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously),
        };

        var cacLuot = Enumerable.Range(0, 8).Select(async i =>
        {
            await using var phien = fixture.TaoPhien();
            await batDau.Task;
            return await phien.ExecuteInTransactionAsync(async ct =>
            {
                var viTri = i % cap.Length;
                var duLieu = cap[viTri];
                var sucChua = await new SucChuaRepository(phien).KhoaVaDocAsync(duLieu.MaChuyenBay, duLieu.MaHangVe, ct);
                Assert.True(Assert.IsType<SucChuaGiaoDich>(sucChua).SoGheTrong > 0);
                daKhoa[viTri].TrySetResult();
                await daKhoa[1 - viTri].Task.WaitAsync(TimeSpan.FromSeconds(10), ct);

                return laVe
                    ? (await new VeRepository(phien).ThemAsync(duLieu, null, ngay, ct)).MaVe
                    : (await new PhieuDatChoRepository(phien).ThemAsync(duLieu, ngay, ct)).MaPhieuDat;
            });
        }).ToArray();

        batDau.SetResult();
        var cacMa = await Task.WhenAll(cacLuot);
        var tienTo = laVe ? "VE20500103" : "PD20500103";
        Assert.Equal(Enumerable.Range(1, cacMa.Length).Select(i => $"{tienTo}{i:D5}"), cacMa.Order(StringComparer.Ordinal));
    }
}
