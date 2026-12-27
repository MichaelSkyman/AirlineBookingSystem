using AirlineBooking.BLL.HeThong;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Enums;
using AirlineBooking.Common.Loi;
using AirlineBooking.Common.ThoiGian;
using AirlineBooking.DAL.GiaoDich;

namespace AirlineBooking.BLL.GiaoDich;

public sealed record HangGiaoDich(HangVeDto Hang, int Tong, long Trong, decimal? Gia, string? LyDo);
public sealed record ChonHang(ChuyenBayDto Chuyen, IReadOnlyList<HangGiaoDich> Hang,
    DateTime? HanXuat, string? LyDo, HangGiaoDich? DaChon)
{
    public string? TenSanBayDi { get; init; }
    public string? TenSanBayDen { get; init; }

    public ChuyenHangGiaoDichDto? BaoGia => DaChon is { LyDo: null, Gia: decimal gia } h
        ? new(Chuyen.MaChuyenBay, Chuyen.MaSanBayDi, Chuyen.MaSanBayDen, Chuyen.NgayGioKhoiHanh,
            h.Hang.MaHangVe, h.Hang.TenHangVe, gia, h.Tong, h.Trong)
        {
            TenSanBayDi = TenSanBayDi,
            TenSanBayDen = TenSanBayDen,
            HangGoiY = GoiYHangKhac(h.Hang.MaHangVe)
        }
        : null;

    public IReadOnlyList<HangVeGoiYDto> GoiYHangKhac(string maHangHienTai) =>
        Hang.Where(h => !string.Equals(h.Hang.MaHangVe, maHangHienTai, StringComparison.OrdinalIgnoreCase)
            && h.LyDo is null && h.Gia.HasValue)
            .Select(h => new HangVeGoiYDto(h.Hang.MaHangVe, h.Hang.TenHangVe, h.Gia!.Value, h.Trong))
            .ToArray();
}
public sealed record DongTimChuyen(ChuyenBayDto Chuyen, string TenDi, string TenDen, long? Trong, string? LyDo);
public sealed record KetQuaTimChuyen(IReadOnlyList<SanBayDto> SanBay, KetQuaPhanTrang<DongTimChuyen>? Trang);

public sealed record LichChungTu(ChuyenBayDto? Chuyen, string? TenHang, DateTime? HanXuat, string? LyDo);

public interface IChonChuyenService
{
    Task<LichChungTu> DocLichPhieuDeInAsync(PhieuDatChoDto phieu, CancellationToken ct);
    Task<LichChungTu> DocLichVeAsync(string ma, string hang, CancellationToken ct);
    Task<LichChungTu> DocLichAsync(string ma, string hang, bool dangCho, CancellationToken ct);
    Task<KetQuaTimChuyen> TimAsync(LocChuyen? loc, bool datTruoc, CancellationToken ct);
    Task<IReadOnlyDictionary<string,string>> CanhBaoHanDatAsync(
        IReadOnlyList<KetQuaTraCuuChuyenBay> trang, CancellationToken ct);
    Task<ChonHang> XemAsync(string ma, string? hang, bool datTruoc, CancellationToken ct);
}

public sealed class ChonChuyenService(ITimChuyenService tim, IPhanBoRepository kho, IAuthContext auth, IDongHo dongHo)
    : IChonChuyenService
{
    public async Task<LichChungTu> DocLichVeAsync(string ma, string hang, CancellationToken ct)
    {
        QuyTacGiaoDich.YeuCauQuyen(auth);
        var lich = await kho.DocLichVeAsync(ma, hang, ct);
        return lich is { } duLieu
            ? new(duLieu.Chuyen, duLieu.TenHang, null, null)
            : new(null, null, null, "Chưa tải được lịch bay bổ sung. Vẫn có thể in thông tin vé đã lưu.");
    }

    // Dữ liệu bổ sung của bản in, không dùng làm điều kiện thu tiền.
    public async Task<LichChungTu> DocLichPhieuDeInAsync(PhieuDatChoDto phieu, CancellationToken ct)
    {
        QuyTacGiaoDich.YeuCauQuyen(auth);
        var lich = await kho.DocLichVeAsync(phieu.MaChuyenBay, phieu.MaHangVe, ct);
        if (lich is not { } duLieu)
            return new(null, null, null, "Chưa tải được lịch bay bổ sung. Vẫn có thể in phiếu đã lưu.");

        var (chuyen, tenHang) = duLieu;
        if (phieu.TrangThai != TrangThaiPhieuDat.DangCho)
            return new(chuyen, tenHang, null, null);

        var ngay = chuyen.NgayGioKhoiHanh.Date;
        var soNgay = await kho.DocSoNgayHuyDeInAsync(ct);
        if (soNgay is not int soNgayHuy || soNgayHuy < 0 || soNgayHuy > (ngay - DateTime.MinValue).Days)
            return new(chuyen, tenHang, null, "Chưa xác minh được hạn xuất vé. Hãy kiểm tra trước khi thu tiền.");

        var hanXuat = ngay.AddDays(-soNgayHuy);
        try
        {
            var luc = dongHo.BayGio;
            QuyTacGiaoDich.KiemTraChuyenHoatDong(chuyen);
            QuyTacGiaoDich.KiemTraChuaKhoiHanh(chuyen, luc);
            QuyTacGiaoDich.KiemTraHanXuat(chuyen, soNgayHuy, luc);
            return new(chuyen, tenHang, hanXuat, null);
        }
        catch (NghiepVuException loi)
        {
            return new(chuyen, tenHang, hanXuat, loi.Message);
        }
    }

    // Lịch và hạn theo quy định hiện hành. Không tính lại giá trên chứng từ đã phát hành.
    public async Task<LichChungTu> DocLichAsync(string ma, string hang, bool dangCho, CancellationToken ct)
    {
        QuyTacGiaoDich.YeuCauQuyen(auth);
        var ds = await kho.DocAsync([ma], ct);
        if (!ds.TryGetValue(ma, out var p))
            return new(null, null, null, "Không tìm thấy lịch bay. Vui lòng đối soát trước khi thu tiền.");
        var cap = p.CacHang.FirstOrDefault(c => string.Equals(c.HangVe.MaHangVe, hang, StringComparison.OrdinalIgnoreCase));
        if (!dangCho) return new(p.Chuyen, cap?.HangVe.TenHangVe, null, null);
        var han = await kho.DocHanAsync(ct);
        var ngay = p.Chuyen.NgayGioKhoiHanh.Date;
        if (han.Huy is not int soNgay || soNgay < 0 || soNgay > (ngay - DateTime.MinValue).Days)
            return new(p.Chuyen, cap?.HangVe.TenHangVe, null, "Không xác định được hạn xuất vé. Chưa thu tiền.");
        var moc = ngay.AddDays(-soNgay);
        if (cap == null) return new(p.Chuyen, null, moc, "Không tìm thấy phân bổ hạng vé.");
        try
        {
            var luc = dongHo.BayGio;
            QuyTacGiaoDich.KiemTraCapHoatDong(cap);
            QuyTacGiaoDich.KiemTraChuaKhoiHanh(p.Chuyen, luc);
            QuyTacGiaoDich.KiemTraHanXuat(p.Chuyen, soNgay, luc);
            return new(p.Chuyen, cap.HangVe.TenHangVe, moc, null);
        }
        catch (NghiepVuException loi)
        {
            return new(p.Chuyen, cap.HangVe.TenHangVe, moc, loi.Message);
        }
    }

    public async Task<KetQuaTimChuyen> TimAsync(LocChuyen? loc, bool datTruoc, CancellationToken ct)
    {
        QuyTacGiaoDich.YeuCauQuyen(auth);
        var sb = await tim.SanBayAsync(ct);
        if (loc is null) return new(sb, null);
        var luc = dongHo.BayGio;
        var trang = await tim.TimAsync(loc, sb, luc, ct);
        var ds = new List<DongTimChuyen>();
        if (trang.DanhSach.Count > 0)
        {
            var ma = trang.DanhSach.Select(t => t.Chuyen.MaChuyenBay).ToArray();
            var phanBo = await kho.DocAsync(ma, ct);
            var han = datTruoc ? await kho.DocHanAsync(ct) : null;
            foreach (var t in trang.DanhSach)
            {
                // So toàn bộ lịch, tuyến, giá, trạng thái. Không ghép dữ liệu chỉ theo mã.
                if (!phanBo.TryGetValue(t.Chuyen.MaChuyenBay, out var p) || t.Chuyen != p.Chuyen)
                {
                    ds.Add(new(t.Chuyen, t.TenDi, t.TenDen, null, "Lịch đã thay đổi. Hãy tìm lại."));
                    continue;
                }
                var kq = DanhGia(p, luc, han);
                var mo = kq.Hang.Where(h => h.Hang.TrangThai).ToList();
                long? trong = mo.Any(h => h.Trong < 0) ? null : mo.Sum(h => h.Trong);
                ds.Add(new(t.Chuyen, t.TenDi, t.TenDen, trong, kq.LyDo));
            }
        }
        return new(sb, new(ds, trang.TongSoDong, trang.TrangHienTai, trang.KichThuocTrang));
    }

    // BM4 chỉ cần một lần đọc QĐ3 cho cả trang. BM3 vẫn tự kiểm tra lại.
    public async Task<IReadOnlyDictionary<string,string>> CanhBaoHanDatAsync(
        IReadOnlyList<KetQuaTraCuuChuyenBay> trang, CancellationToken ct)
    {
        QuyTacGiaoDich.YeuCauQuyen(auth);
        var loi = new Dictionary<string,string>();
        if (trang.Count == 0) return loi;
        var han = await kho.DocHanAsync(ct);
        var luc = dongHo.BayGio;
        foreach (var cb in trang)
        {
            try { QuyTacGiaoDich.KiemTraHanDat(cb.NgayGioKhoiHanh, han.Dat, han.Huy, luc); }
            catch (DuLieuKhongHopLeException ex) { loi[cb.MaChuyenBay] = ex.Message; }
            catch (InvalidOperationException) { loi[cb.MaChuyenBay] = "Chưa có quy định đặt trước hợp lệ."; }
        }
        return loi;
    }

    public async Task<ChonHang> XemAsync(string ma, string? hang, bool datTruoc, CancellationToken ct)
    {
        QuyTacGiaoDich.YeuCauQuyen(auth);
        QuyTacGiaoDich.KiemTraMaChuyen(ma);
        if (!string.IsNullOrWhiteSpace(hang)) QuyTacGiaoDich.KiemTraMaCap(ma, hang);
        ma = ma.ToUpperInvariant();
        var tap = await kho.DocAsync([ma], ct);
        if (!tap.TryGetValue(ma, out var p)) throw new KhongTimThayException("Không tìm thấy chuyến bay.");
        var luc = dongHo.BayGio;
        QuyTacGiaoDich.KiemTraChuyenHoatDong(p.Chuyen);
        QuyTacGiaoDich.KiemTraChuaKhoiHanh(p.Chuyen, luc);
        if (!string.IsNullOrWhiteSpace(hang))
        {
            var cap = p.CacHang.SingleOrDefault(h => string.Equals(h.HangVe.MaHangVe, hang, StringComparison.OrdinalIgnoreCase))
                ?? throw new KhongTimThayException("Không tìm thấy hạng vé trên chuyến.");
            QuyTacGiaoDich.KiemTraCapHoatDong(cap);
        }
        var kq = DanhGia(p, luc, datTruoc ? await kho.DocHanAsync(ct) : null);
        return kq with { DaChon = kq.Hang.SingleOrDefault(h => string.Equals(h.Hang.MaHangVe, hang, StringComparison.OrdinalIgnoreCase)) };
    }

    private static ChonHang DanhGia(PhanBo p, DateTime luc, HanPhieu? han)
    {
        var chuyen = p.Chuyen;
        string? lyDo = null;
        DateTime? hanXuat = null;
        try
        {
            QuyTacGiaoDich.KiemTraChuyenHoatDong(chuyen);
            QuyTacGiaoDich.KiemTraChuaKhoiHanh(chuyen, luc);
            if (han is not null)
            {
                QuyTacGiaoDich.KiemTraHanDat(chuyen, han.Dat, han.Huy, luc);
                hanXuat = chuyen.NgayGioKhoiHanh.Date.AddDays(-han.Huy!.Value);
            }
        }
        catch (DuLieuKhongHopLeException ex) { lyDo = ex.Message; }
        catch (InvalidOperationException) { lyDo = "Chưa có quy định đặt trước hợp lệ."; }

        var ds = new List<HangGiaoDich>();
        foreach (var cap in p.CacHang)
        {
            decimal? gia = null;
            string? loi = lyDo;
            try
            {
                gia = QuyTacGiaoDich.TinhGiaHienTai(chuyen, cap.HangVe);
                QuyTacGiaoDich.KiemTraCapHoatDong(cap);
                if (cap.SoGheTrong < 0) loi = "Sức chứa không nhất quán. Hãy kiểm tra lại.";
                else QuyTacGiaoDich.KiemTraConGhe(cap, han is null ? "BR-2.4" : "BR-3.2");
            }
            catch (NghiepVuException ex) { loi = ex.Message; }
            ds.Add(new(cap.HangVe, cap.SoGhe, cap.SoGheTrong, gia, loi));
        }

        if (ds.All(h => h.LyDo != null))
            lyDo ??= ds.FirstOrDefault(h => h.Hang.TrangThai && (h.Gia is null || h.Trong < 0))?.LyDo
                ?? "Không còn hạng vé đang mở và còn chỗ trên chuyến này.";
        return new(chuyen, ds, hanXuat, lyDo, null)
        {
            TenSanBayDi = p.TenSanBayDi,
            TenSanBayDen = p.TenSanBayDen
        };
    }
}
