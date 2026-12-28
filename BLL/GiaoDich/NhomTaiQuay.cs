using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Loi;
using AirlineBooking.DAL.GiaoDich;

namespace AirlineBooking.BLL.GiaoDich;

public sealed record NhomTaiQuay(ChuyenHangGiaoDichDto BaoGia, IReadOnlyList<YeuCauGiaoDichDto> Khach, string? ThanhToan, DateTime? HanXuat = null)
{
    public static void KiemTraThanhToan(string? cach)
    {
        if (cach is not ("CASH" or "QR" or "POS"))
            throw new DuLieuKhongHopLeException("Hãy chọn cách thanh toán tại quầy.");
    }

    public static HanhKhachDto[] KiemTra(IReadOnlyList<YeuCauGiaoDichDto> ds, string chuyen, string hang)
    {
        if (ds.Count is < 1 or > 5)
            throw new DuLieuKhongHopLeException("Mỗi giao dịch cần từ 1 đến 5 hành khách.");
        QuyTacGiaoDich.KiemTraMaCap(chuyen, hang);
        return ds.Select(k =>
        {
            if (k.MaChuyenBay != chuyen || k.MaHangVe != hang)
                throw new DuLieuKhongHopLeException("Mọi hành khách phải cùng chuyến và hạng vé.");
            return QuyTacHanhKhach.KiemTraVaChuanHoa(k);
        }).ToArray();
    }

    // Dùng cả khi xem lại và khi đọc lại sau xung đột. Không giữ khóa trong lúc nhập liệu.
    public (ChuyenHangGiaoDichDto? Gia, string? LyDo) SoVoi(ChonHang hienTai)
    {
        var moi = hienTai.BaoGia;
        if (moi == null)
            return (null, hienTai.DaChon?.LyDo ?? hienTai.LyDo ?? "Không còn hạng vé đã chọn.");
        if (moi.SoGheTrong < Khach.Count)
            return (null, $"Chỉ còn {moi.SoGheTrong} ghế cho {Khach.Count} hành khách. Vui lòng chọn lại.");
        if (moi.MaChuyenBay != BaoGia.MaChuyenBay || moi.MaHangVe != BaoGia.MaHangVe ||
            moi.MaSanBayDi != BaoGia.MaSanBayDi || moi.MaSanBayDen != BaoGia.MaSanBayDen ||
            moi.NgayGioKhoiHanh != BaoGia.NgayGioKhoiHanh)
            return (null, "Lịch bay đã thay đổi. Vui lòng chọn lại chuyến.");
        if (HanXuat != hienTai.HanXuat)
            return (null, "Hạn giữ chỗ đã thay đổi. Vui lòng chọn lại chuyến.");
        if (moi.GiaDuKien != BaoGia.GiaDuKien)
            return (moi, "Giá vé đã thay đổi. Hãy kiểm tra tổng tiền và xem lại giao dịch.");
        if (moi.TenHangVe != BaoGia.TenHangVe)
            return (moi, "Tên hạng đã thay đổi. Vui lòng xem lại giao dịch.");
        return (moi, null);
    }

    internal static void DoiChieu(SucChuaGiaoDich cap, int soKhach, decimal gia, ChuyenHangGiaoDichDto? daXem,
        string? maQuyDinhThieuGhe = null)
    {
        if (cap.SoGheTrong < soKhach)
            throw new XungDotException($"Chỉ còn {cap.SoGheTrong} ghế cho {soKhach} hành khách. Chưa lưu giao dịch.", maQuyDinhThieuGhe);
        if (daXem is null) return;
        if (daXem.GiaDuKien != gia)
            throw new XungDotException($"Giá vé đã đổi từ {Common.TienIch.DinhDangHelper.TienVnd(daXem.GiaDuKien)} sang {Common.TienIch.DinhDangHelper.TienVnd(gia)}. Vui lòng xác nhận lại.", "DOI_GIA");
        var cb = cap.ChuyenBay;
        if (daXem.MaSanBayDi != cb.MaSanBayDi || daXem.MaSanBayDen != cb.MaSanBayDen || daXem.NgayGioKhoiHanh != cb.NgayGioKhoiHanh)
            throw new XungDotException("Lịch bay đã thay đổi. Vui lòng chọn lại chuyến.");
    }
}
