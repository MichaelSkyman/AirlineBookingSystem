using AirlineBooking.BLL.HeThong;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.HeThong;
using AirlineBooking.Common.Loi;
using AirlineBooking.DAL.GiaoDich;

namespace AirlineBooking.BLL.GiaoDich;

internal static class QuyTacGiaoDich
{
    internal static int YeuCauQuyen(IAuthContext auth) =>
        auth.DaDangNhap && auth.MaNguoiDung is int ma && PhanQuyen.DuocPhep(auth.VaiTro, PhanQuyen.BanVeDatVe)
            ? ma
            : throw new KhongDuQuyenException(maQuyDinh: "SE-3");

    internal static void KiemTraMaCap(string maChuyenBay, string maHangVe)
    {
        KiemTraMaChuyen(maChuyenBay);
        KiemTraMaCap(maHangVe, 2, nameof(YeuCauGiaoDichDto.MaHangVe));
    }

    internal static void KiemTraMaChungTu(string? ma, string tienTo, string tenTruong)
    {
        if (ma is null || ma.Length != 15 || !ma.StartsWith(tienTo, StringComparison.OrdinalIgnoreCase)
            || !ma[tienTo.Length..].All(char.IsAsciiDigit))
        {
            throw new DuLieuKhongHopLeException("Mã vé hoặc mã phiếu đặt không hợp lệ.", tenTruong: tenTruong);
        }
    }

    internal static void KiemTraMaChuyen(string maChuyenBay) =>
        KiemTraMaCap(maChuyenBay, 3, nameof(YeuCauGiaoDichDto.MaChuyenBay));

    internal static void KiemTraChuyenHoatDong(ChuyenBayDto chuyen)
    {
        if (chuyen.DaXoa)
        {
            throw new DuLieuKhongHopLeException("Chuyến bay đã ngừng khai thác.",
                tenTruong: nameof(YeuCauGiaoDichDto.MaChuyenBay));
        }
    }

    internal static void KiemTraCapHoatDong(SucChuaGiaoDich cap)
    {
        KiemTraChuyenHoatDong(cap.ChuyenBay);
        // Giả định tạm thời cho cả phiếu đã giữ: hạng phải còn hoạt động tại thời điểm xuất vé.
        if (!cap.HangVe.TrangThai)
        {
            throw new DuLieuKhongHopLeException("Hạng vé đã ngừng hoạt động.",
                tenTruong: nameof(YeuCauGiaoDichDto.MaHangVe));
        }
    }

    internal static void KiemTraChuaKhoiHanh(ChuyenBayDto chuyen, DateTime thoiDiemUtc7)
    {
        if (chuyen.NgayGioKhoiHanh <= thoiDiemUtc7)
        {
            throw new DuLieuKhongHopLeException("Chuyến bay đã đến giờ khởi hành.",
                tenTruong: nameof(YeuCauGiaoDichDto.MaChuyenBay));
        }
    }

    internal static void KiemTraConGhe(SucChuaGiaoDich cap, string maQuyDinh)
    {
        if (cap.SoGheTrong <= 0)
        {
            throw new XungDotException("Hạng vé của chuyến bay đã hết ghế.", maQuyDinh);
        }
    }

    internal static string TaoThongBaoHetGhe(IReadOnlyList<HangVeConGheDto> goiY) =>
        goiY.Count == 0
            ? "Hạng vé của chuyến bay đã hết ghế. Chuyến bay hiện không còn hạng vé khác trống."
            : $"Hạng vé của chuyến bay đã hết ghế. Gợi ý hạng vé khác còn ghế: {string.Join(", ", goiY.Select(h => $"{h.TenHangVe} ({h.MaHangVe}: {h.SoGheTrong} ghế)"))}.";

    internal static decimal TinhGiaHienTai(ChuyenBayDto chuyen, HangVeDto hang)
    {
        // Thiết kế mục 4.1 xác định công thức phần trăm. Cách làm tròn giữa hai mức đồng còn chờ chốt.
        var gia = decimal.Round(chuyen.DonGia * hang.TiLeDonGia / 100m, 0, MidpointRounding.AwayFromZero);
        if (gia is <= 0 or > 999_999_999_999_999_999m)
        {
            throw new DuLieuKhongHopLeException("Giá tính theo đơn giá chuyến và hạng vé nằm ngoài phạm vi lưu trữ.");
        }

        return gia;
    }

    internal static void KiemTraHanXuat(ChuyenBayDto chuyen, int? soNgayHuy, DateTime thoiDiemUtc7)
    {
        // Tạm dùng mốc 00:00 của ngày hủy theo mục 5, với QĐ3 đang hiệu lực khi xử lý phiếu.
        var ngayHuy = LaySoNgayHuy(soNgayHuy);
        if (SoNgayConLai(chuyen.NgayGioKhoiHanh, thoiDiemUtc7) <= ngayHuy)
        {
            throw new XungDotException("Phiếu đặt chỗ đã quá hạn xuất vé.");
        }
    }

    internal static void KiemTraHanDat(ChuyenBayDto chuyen, int? soNgayDat, int? soNgayHuy, DateTime thoiDiemUtc7) =>
        KiemTraHanDat(chuyen.NgayGioKhoiHanh, soNgayDat, soNgayHuy, thoiDiemUtc7);

    internal static void KiemTraHanDat(DateTime khoiHanh, int? soNgayDat, int? soNgayHuy, DateTime thoiDiemUtc7)
    {
        var ngayHuy = LaySoNgayHuy(soNgayHuy);
        if (soNgayDat is null || soNgayDat.Value <= ngayHuy)
        {
            throw new InvalidOperationException(
                $"{TenThamSo.SoNgayDatVeTruocToiThieu} phải lớn hơn {TenThamSo.SoNgayHuyPhieuTruocKhoiHanh}.");
        }

        // Tạm tính theo ngày lịch UTC+7 và cho phép đặt khi chênh lệch đúng số ngày tối thiểu.
        if (SoNgayConLai(khoiHanh, thoiDiemUtc7) < soNgayDat.Value)
        {
            throw new DuLieuKhongHopLeException(
                $"Đã hết thời hạn đặt trước của chuyến bay. Chỉ được đặt trước chậm nhất {soNgayDat.Value} ngày trước ngày khởi hành.",
                tenTruong: nameof(YeuCauGiaoDichDto.MaChuyenBay));
        }
    }

    private static int LaySoNgayHuy(int? soNgayHuy) => soNgayHuy is >= 0
        ? soNgayHuy.Value
        : throw new InvalidOperationException($"Thiếu hoặc sai tham số {TenThamSo.SoNgayHuyPhieuTruocKhoiHanh}.");

    private static int SoNgayConLai(DateTime khoiHanh, DateTime thoiDiemUtc7) =>
        DateOnly.FromDateTime(khoiHanh).DayNumber - DateOnly.FromDateTime(thoiDiemUtc7).DayNumber;

    private static void KiemTraMaCap(string? ma, int doDaiToiThieu, string tenTruong)
    {
        if (ma is null || ma.Length < doDaiToiThieu || ma.Length > 10 || !ma.All(char.IsAsciiLetterOrDigit))
        {
            throw new DuLieuKhongHopLeException("Mã chuyến bay hoặc hạng vé không hợp lệ.", tenTruong: tenTruong);
        }
    }
}
