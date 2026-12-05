using System.Globalization;
using AirlineBooking.Common.HangSo;

namespace AirlineBooking.Common.TienIch;

/// <summary>Định dạng tiền VNĐ, ngày dd/MM/yyyy và tỉ lệ hiển thị thống nhất.</summary>
public static class DinhDangHelper
{
    private static readonly NumberFormatInfo DinhDangSoVietNam = new()
    {
        NumberGroupSeparator = ".",
        NumberDecimalSeparator = ",",
        NumberDecimalDigits = 0,
    };

    private static readonly NumberFormatInfo DinhDangPhanTramVietNam = new()
    {
        NumberGroupSeparator = ".",
        NumberDecimalSeparator = ",",
        NumberDecimalDigits = 2,
    };

    public static string TienVnd(decimal soTien, bool kemDonVi = true)
    {
        var soDaLamTron = Math.Round(soTien, 0, MidpointRounding.AwayFromZero);
        var chuoi = soDaLamTron.ToString("N0", DinhDangSoVietNam);
        return kemDonVi ? $"{chuoi} VNĐ" : chuoi;
    }

    public static string Ngay(DateTime ngay) =>
        ngay.ToString(HangSoChung.DinhDang.Ngay, CultureInfo.InvariantCulture);

    public static string Ngay(DateOnly ngay) =>
        ngay.ToString(HangSoChung.DinhDang.Ngay, CultureInfo.InvariantCulture);

    public static string NgayGio(DateTime ngayGio) =>
        ngayGio.ToString(HangSoChung.DinhDang.NgayGio, CultureInfo.InvariantCulture);

    public static string NgayGioDayDu(DateTime ngayGio) =>
        ngayGio.ToString(HangSoChung.DinhDang.NgayGioDayDu, CultureInfo.InvariantCulture);

    public static string PhanTram(decimal tiLe) =>
        $"{tiLe.ToString("N2", DinhDangPhanTramVietNam)}%";

    public static string ThoiGianBay(int soPhut)
    {
        if (soPhut < 60)
        {
            return $"{soPhut} phút";
        }

        var gio = soPhut / 60;
        var phut = soPhut % 60;
        return phut == 0 ? $"{gio} giờ" : $"{gio} giờ {phut} phút";
    }
}
