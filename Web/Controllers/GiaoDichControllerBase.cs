using System.Data.Common;
using AirlineBooking.Web.BaoMat;
using AirlineBooking.BLL.GiaoDich;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Loi;
using AirlineBooking.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace AirlineBooking.Web.Controllers;

public abstract class GiaoDichControllerBase(IBanVeService banVe) : Controller
{
    protected IBanVeService BanVe { get; } = banVe;

    protected KhoYDinh Kho => HttpContext.RequestServices.GetRequiredService<KhoYDinh>();

    protected async Task<IActionResult> ChonAsync(BoLocGiaoDich loc, IChonChuyenService doc, bool datTruoc, CancellationToken ct)
    {
        var tim = new TimChuyenModel(loc);
        var model = new GiaoDichFormModel { TimChuyen = tim, DatTruoc = datTruoc };
        var coMa = Request.Query.ContainsKey(nameof(loc.MaChuyenBay)) || Request.Query.ContainsKey(nameof(loc.MaHangVe));
        try
        {
            var boLoc = new[] { "di", "den", "ngay", "maChuyenTim", "trang" };
            var biDanh = new[] { "maSanBayDi", "maSanBayDen", "tuNgay", "denNgay", "ngayKhoiHanh" };
            if ((coMa && boLoc.Any(Request.Query.ContainsKey)) || biDanh.Any(Request.Query.ContainsKey)
                || !ModelState.IsValid || Request.Query.Any(k => k.Value.Count != 1 || k.Key.Contains('.'))
                || loc.ThaoTac is not (null or "tim" or "dao" or "tat-ca"))
            {
                ModelState.Clear();
                throw new DuLieuKhongHopLeException("Ngày, số trang hoặc tham số tìm kiếm không hợp lệ.");
            }

            if (coMa || tim.ChiDoc)
            {
                if (loc.ThaoTac is "tim" or "dao" || (tim.ChiDoc && loc.MaHangVe is not null))
                    throw new DuLieuKhongHopLeException("Vui lòng chọn lại chuyến bay.");
                tim.Chon = await doc.XemAsync(loc.MaChuyenBay ?? "", loc.MaHangVe, datTruoc, ct);
                if (tim.Chon.BaoGia is { } gia)
                {
                    model.MaChuyenBay = gia.MaChuyenBay;
                    model.MaHangVe = gia.MaHangVe;
                    model.ChuyenHang = gia;
                    model.HanXuat = tim.Chon.HanXuat;
                    model.YDinh = Kho.Cap(User, datTruoc, model.ChuyenHang, model.HanXuat);
                }
            }
            else
            {
                loc.Di = loc.Di?.Trim().ToUpperInvariant();
                loc.Den = loc.Den?.Trim().ToUpperInvariant();
                if (loc.ThaoTac == "dao")
                {
                    (loc.Di, loc.Den) = (loc.Den, loc.Di);
                    loc.Trang = 1;
                }
                LocChuyen? locTim = Request.Query.Count == 0 || loc.ThaoTac == "dao" ? null
                    : new(loc.Di, loc.Den, loc.Ngay?.ToDateTime(TimeOnly.MinValue), loc.MaChuyenTim, loc.Trang);
                tim.KetQua = await doc.TimAsync(locTim, datTruoc, ct);
            }
        }
        catch (NghiepVuException loi) when (loi is DuLieuKhongHopLeException or KhongTimThayException)
        {
            GanLoi(loi);
            if (!coMa && !tim.ChiDoc) tim.KetQua = await doc.TimAsync(null, datTruoc, ct);
        }
        return View("Index", model);
    }

    protected async Task<IActionResult> GhiTaiQuayAsync(GiaoDichFormModel m, bool dat,
        Func<NhomTaiQuay, Task<string[]>> ghi, Func<string, IActionResult> dich, CancellationToken ct)
    {
        m.DatTruoc = dat;
        var form = await Request.ReadFormAsync(ct);
        // Không để binder bỏ qua hàng bị chèn, đánh số sai hoặc vượt số khách.
        static bool SaiDong(string key, string? value, int so)
        {
            foreach (var prefix in new[] { "Ten", "Giay", "Sdt" })
            {
                if (!key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                if (key.Length != prefix.Length + 1 || key[^1] is < '2' or > '5') return true;
                return key[^1] - '0' > so && !string.IsNullOrEmpty(value);
            }
            return key.StartsWith("model.", StringComparison.OrdinalIgnoreCase) || key.Contains('[');
        }
        if (form.Any(x => x.Value.Count != 1 || SaiDong(x.Key, x.Value[0], m.SoKhach)) || m.SoKhach is < 1 or > 5)
            ModelState.AddModelError("", "Số khách hoặc trường gửi không hợp lệ.");
        var ds = new List<YeuCauGiaoDichDto> { m.TaoYeuCau() };
        for (var i = 2; i <= Math.Min(m.SoKhach,5); i++)
            ds.Add(new(m.MaChuyenBay!, m.MaHangVe!, form[$"Ten{i}"],form[$"Giay{i}"],form[$"Sdt{i}"]));
        m.Khach = ds;
        try
        {
            if (m.Buoc == "doi-hang-nhap")
                return await DoiHangNhapAsync(m, ds, dat, ct);

            // Nhân viên chọn hạng mới trước khi thu. Chỉ cấp nháp, phải xem lại trước khi lưu.
            if (m.Buoc == "chon-lai")
            {
                if (!ModelState.IsValid || m.DaThu != null || m.ThanhToan != null || m.YDinh != null)
                    throw new DuLieuKhongHopLeException("Vui lòng chọn lại hạng vé.");
                NhomTaiQuay.KiemTra(ds, m.MaChuyenBay!, m.MaHangVe!);
                var doc = HttpContext.RequestServices.GetRequiredService<IChonChuyenService>();
                var kq = await doc.XemAsync(m.MaChuyenBay!, m.MaHangVe, dat, ct);
                if (kq.BaoGia is not { } capMoi || capMoi.SoGheTrong < ds.Count)
                {
                    HienGoiY(m, kq);
                    GanLoi(new XungDotException(kq.DaChon?.LyDo ?? "Hạng vừa chọn không đủ chỗ cho cả nhóm."));
                    return View("Index", m);
                }
                m.MaChuyenBay = capMoi.MaChuyenBay;
                m.MaHangVe = capMoi.MaHangVe;
                m.ChuyenHang = capMoi;
                m.HanXuat = kq.HanXuat;
                m.YDinh = Kho.Cap(User, dat, capMoi, kq.HanXuat);
                return View("Index", m);
            }

            var (gia,han) = Kho.BaoGia(m.YDinh, User, dat);
            m.HanXuat = han;
            m.ChuyenHang = gia;
            if (!ModelState.IsValid)
            {
                Response.StatusCode = 400;
                return View("Index",m);
            }
            if (gia.MaChuyenBay != m.MaChuyenBay || gia.MaHangVe != m.MaHangVe)
            {
                await BanVe.XemChuyenHangAsync(m.MaChuyenBay!,m.MaHangVe!,ct);
                throw new DuLieuKhongHopLeException("Chuyến hoặc hạng không khớp.");
            }
            var khach = NhomTaiQuay.KiemTra(ds,gia.MaChuyenBay,gia.MaHangVe);
            if (m.Buoc == "sua")
            {
                Kho.DongDeSua(m.YDinh!, User, dat);
                m.YDinh = Kho.Cap(User,dat,gia,han);
                return View("Index",m);
            }
            var xem = m.Buoc == "xem";
            if (!xem && m.Buoc != "luu") throw new DuLieuKhongHopLeException("Thiếu bước xác nhận.");
            if (dat && (m.ThanhToan != null || m.DaThu != null))
                throw new DuLieuKhongHopLeException("Đặt trước không thu tiền.");
            if (!dat)
            {
                NhomTaiQuay.KiemTraThanhToan(m.ThanhToan);
                if (!xem && m.DaThu != "co") throw new DuLieuKhongHopLeException("Cần xác nhận đã thu tiền tại quầy.");
            }
            var nhom = new NhomTaiQuay(gia, ds, m.ThanhToan, han);
            if (xem)
            {
                var (moi, lyDo, hienTai) = await DocLaiAsync(nhom, dat, ct);
                var daGhi = Kho.BatDau(m.YDinh!, User, dat, khach, m.ThanhToan, xem: true, thuHoi: lyDo != null);
                if (daGhi != null) return dich(daGhi[0]);
                if (lyDo != null)
                {
                    GanLoi(new XungDotException(lyDo));
                    BaoLai(m, moi);
                    // Chỉ gợi ý giao dịch mới trước thu tiền, sau khi intent cũ đã bị thu hồi.
                    if (moi is null && hienTai?.DaChon is { } chonCu && chonCu.Trong >= 0 && chonCu.Trong < ds.Count)
                        HienGoiY(m, hienTai);
                }
                else
                {
                    m.ChuyenHang = moi;
                    m.XemLai = true;
                }
                return View("Index", m);
            }

            // Replay hoàn tất được trả trước khi xét điều kiện của một lần mua mới.
            var cu = Kho.BatDau(m.YDinh!, User, dat, khach, m.ThanhToan, xem: false);
            if (cu != null) return dich(cu[0]);

            string[] ma;
            try
            {
                ma = await ghi(nhom);
            }
            catch (NghiepVuException)
            {
                Kho.KetThuc(m.YDinh!, null);
                throw;
            }
            catch
            {
                Kho.KetThuc(m.YDinh!, null, chuaRo:true);
                throw;
            }
            Kho.KetThuc(m.YDinh!, ma);
            TempData["ThongBao"] = $"Đã lưu {ma.Length} chứng từ.";
            return dich(ma[0]);
        }
        catch (NghiepVuException loi) when (loi.MaHttp is 400 or 404 or 409 or 410)
        {
            GanLoi(loi);
            if (!dat && m.Buoc == "luu" && m.DaThu == "co")
                ModelState.AddModelError("", "Đối soát tiền và chứng từ với quản lý, không thu lại tiền.");
            if (loi.MaQuyDinh == "DOI_GIA" && m.ChuyenHang is { } gia)
            {
                var (moi, lyDo, _) = await DocLaiAsync(new(gia, ds, m.ThanhToan, m.HanXuat), dat, ct);
                if (moi == null && lyDo != null) ModelState.AddModelError("", lyDo);
                BaoLai(m, moi);
            }
            else if (!dat && m.Buoc == "luu" && m.DaThu == "co" &&
                     loi.MaQuyDinh == "BR-2.4" && m.ChuyenHang is { } giaDaXem)
            {
                m.ChuyenHang = null;
                await DocGoiYSauTranhGheAsync(m, giaDaXem, ct);
            }
            else if ((loi.MaHttp != 400 || m.Buoc != "xem") && m.Buoc != "doi-hang-nhap") m.ChuyenHang = null;
            return View("Index",m);
        }
    }

    private async Task<IActionResult> DoiHangNhapAsync(GiaoDichFormModel m, List<YeuCauGiaoDichDto> khach,
        bool dat, CancellationToken ct)
    {
        // Có thể đổi hạng khi chưa nhập khách. Khi xem lại, giữ đầy đủ validation cũ.
        foreach (var ten in new[] { nameof(m.HoTenHanhKhach), nameof(m.CMND), nameof(m.DienThoai) })
            ModelState.Remove(ten);
        if (!ModelState.IsValid || m.DaThu is not null || (dat && m.ThanhToan is not null) ||
            khach.Any(k => k.HoTenHanhKhach?.Length > 100 || k.CMND?.Length > 12 || k.DienThoai?.Length > 10))
            throw new DuLieuKhongHopLeException("Thông tin đổi hạng không hợp lệ.");

        var (cu, han) = Kho.BaoGia(m.YDinh, User, dat);
        if (cu.MaChuyenBay != m.MaChuyenBay || cu.MaHangVe != m.MaHangVe ||
            string.IsNullOrWhiteSpace(m.MaHangGoiY) || string.Equals(cu.MaHangVe, m.MaHangGoiY, StringComparison.OrdinalIgnoreCase))
            throw new DuLieuKhongHopLeException("Vui lòng chọn hạng khác trên cùng chuyến bay.");

        m.ChuyenHang = cu with { HangGoiY = [] };
        m.HanXuat = han;
        var doc = HttpContext.RequestServices.GetRequiredService<IChonChuyenService>();
        var kq = await doc.XemAsync(cu.MaChuyenBay, m.MaHangGoiY, dat, ct);
        if (kq.Chuyen.MaSanBayDi != cu.MaSanBayDi || kq.Chuyen.MaSanBayDen != cu.MaSanBayDen ||
            kq.Chuyen.NgayGioKhoiHanh != cu.NgayGioKhoiHanh || kq.HanXuat != han)
            throw new XungDotException("Lịch bay hoặc hạn giữ chỗ đã thay đổi. Vui lòng chọn lại chuyến.");

        if (kq.BaoGia is not { } moi || moi.SoGheTrong < khach.Count)
        {
            var hangHienTai = kq.Hang.FirstOrDefault(h => string.Equals(
                h.Hang.MaHangVe, cu.MaHangVe, StringComparison.OrdinalIgnoreCase));
            // Chỉ cập nhật chỗ hiển thị. Bước xem lại vẫn so giá với báo giá của biểu mẫu hiện tại.
            m.ChuyenHang = cu with
            {
                SoGhe = hangHienTai?.Tong ?? 0,
                SoGheTrong = Math.Max(0, hangHienTai?.Trong ?? 0),
                HangGoiY = kq.GoiYHangKhac(cu.MaHangVe)
            };
            throw new XungDotException(kq.DaChon?.LyDo ?? "Hạng vừa chọn không đủ chỗ cho cả nhóm.");
        }

        m.YDinh = Kho.DoiHangNhap(m.YDinh!, User, dat, moi, kq.HanXuat);
        m.MaHangVe = moi.MaHangVe;
        m.ChuyenHang = moi;
        m.DaDoiHang = true;
        if (cu.GiaDuKien != moi.GiaDuKien) m.DonGiaCu = cu.GiaDuKien;
        return View("Index", m);
    }

    private async Task DocGoiYSauTranhGheAsync(GiaoDichFormModel m, ChuyenHangGiaoDichDto giaDaXem, CancellationToken ct)
    {
        // Giao dịch đã rollback và biểu mẫu cũ đã đóng. Gợi ý sau khi thu tiền chỉ để tham khảo.
        HienGoiY(m, null, canDoiSoatThanhToan: true);
        try
        {
            var nhom = new NhomTaiQuay(giaDaXem, m.Khach, m.ThanhToan, m.HanXuat);
            var (_, _, hienTai) = await DocLaiAsync(nhom, false, ct);
            if (hienTai?.DaChon is { } hang && hang.Trong >= 0 && hang.Trong < nhom.Khach.Count &&
                hienTai.Chuyen.MaSanBayDi == giaDaXem.MaSanBayDi && hienTai.Chuyen.MaSanBayDen == giaDaXem.MaSanBayDen &&
                hienTai.Chuyen.NgayGioKhoiHanh == giaDaXem.NgayGioKhoiHanh)
                HienGoiY(m, hienTai, canDoiSoatThanhToan: true);
        }
        catch (Exception loi) when (loi is DbException or TimeoutException)
        {
            // Không che lỗi 409 ban đầu nếu lần đọc bổ sung không thực hiện được.
            HttpContext.RequestServices.GetRequiredService<ILogger<GiaoDichControllerBase>>().LogWarning(
                "Không đọc được gợi ý hạng vé sau khi bán vé thiếu ghế. Trace ID {TraceId}. Loại lỗi {LoaiLoi}.",
                HttpContext.TraceIdentifier, loi.GetType().Name);
        }
    }

    private static void HienGoiY(GiaoDichFormModel m, ChonHang? chon, bool canDoiSoatThanhToan = false)
    {
        m.TimChuyen = new TimChuyenModel(new BoLocGiaoDich
        {
            MaChuyenBay = chon?.Chuyen.MaChuyenBay ?? m.MaChuyenBay,
            MaHangVe = chon?.DaChon?.Hang.MaHangVe ?? m.MaHangVe
        })
        {
            Chon = chon,
            SoKhachCan = m.Khach.Count,
            KhachPhucHoi = m.Khach,
            DatTruoc = m.DatTruoc,
            CanDoiSoatThanhToan = canDoiSoatThanhToan
        };
    }

    private async Task<(ChuyenHangGiaoDichDto? Gia, string? LyDo, ChonHang? HienTai)> DocLaiAsync(
        NhomTaiQuay nhom, bool dat, CancellationToken ct)
    {
        var doc = HttpContext.RequestServices.GetRequiredService<IChonChuyenService>();
        try
        {
            var cap = nhom.BaoGia;
            var hienTai = await doc.XemAsync(cap.MaChuyenBay, cap.MaHangVe, dat, ct);
            var (gia, lyDo) = nhom.SoVoi(hienTai);
            return (gia, lyDo, hienTai);
        }
        catch (NghiepVuException ex) when (ex is DuLieuKhongHopLeException or KhongTimThayException)
        {
            return (null, ex.Message, null);
        }
    }

    private void BaoLai(GiaoDichFormModel m, ChuyenHangGiaoDichDto? moi)
    {
        m.DaThu = null;
        ModelState.Remove(nameof(m.DaThu));
        ModelState.Remove(nameof(m.YDinh));
        if (moi != null)
        {
            if (m.ChuyenHang!.GiaDuKien != moi.GiaDuKien) m.DonGiaCu = m.ChuyenHang.GiaDuKien;
            m.YDinh = Kho.Cap(User, m.DatTruoc, moi, m.HanXuat);
        }
        m.ChuyenHang = moi;
    }

    protected async Task DocLichAsync(string ma, string hang, bool dangCho, CancellationToken ct)
    {
        ViewData[nameof(LichChungTu)] = await HttpContext.RequestServices.GetRequiredService<IChonChuyenService>()
            .DocLichAsync(ma, hang, dangCho, ct);
    }

    protected Task DocLichPhieuAsync(PhieuDatChoDto p, CancellationToken ct) =>
        DocLichAsync(p.MaChuyenBay, p.MaHangVe, p.TrangThai == AirlineBooking.Common.Enums.TrangThaiPhieuDat.DangCho, ct);

    protected async Task<TraCuuPhieuModel> TimPhieuAsync(IDatVeService datVe, string? maPhieuDat, CancellationToken ct)
    {
        PhieuDatChoDto? phieu = null;
        if (maPhieuDat is not null || Request.Query.ContainsKey(nameof(maPhieuDat)))
        {
            try
            {
                phieu = await datVe.LayPhieuAsync(maPhieuDat ?? "", ct);
            }
            catch (NghiepVuException loi) when (loi is DuLieuKhongHopLeException or KhongTimThayException)
            {
                GanLoi(loi);
            }
        }

        if (phieu != null) await DocLichPhieuAsync(phieu, ct);
        var maVe = phieu?.TrangThai == AirlineBooking.Common.Enums.TrangThaiPhieuDat.DaXuatVe
            ? await BanVe.MaVeTheoPhieuAsync(phieu.MaPhieuDat, ct) : null;
        return new TraCuuPhieuModel(maPhieuDat, phieu, maVe);
    }

    protected void GanLoi(NghiepVuException loi)
    {
        ModelState.AddModelError((loi as DuLieuKhongHopLeException)?.TenTruong ?? "", loi.Message);
        Response.StatusCode = loi.MaHttp;
    }
}
