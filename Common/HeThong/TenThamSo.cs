namespace AirlineBooking.Common.HeThong;

/// <summary>Khóa trong bảng THAMSO (khớp dữ liệu mặc định trong 01_schema.sql).</summary>
public static class TenThamSo
{
    public const string SoSanBayToiDa = "SoSanBayToiDa";
    public const string ThoiGianBayToiThieu = "ThoiGianBayToiThieu";
    public const string SoSanBayTrungGianToiDa = "SoSanBayTrungGianToiDa";
    public const string ThoiGianDungToiThieu = "ThoiGianDungToiThieu";
    public const string ThoiGianDungToiDa = "ThoiGianDungToiDa";
    public const string SoNgayDatVeTruocToiThieu = "SoNgayDatVeTruocToiThieu";
    public const string SoNgayHuyPhieuTruocKhoiHanh = "SoNgayHuyPhieuTruocKhoiHanh";
    public const string RateLimitTaiKhoanMoiPhut = "RateLimitTaiKhoanMoiPhut";
    public const string RateLimitIPMoiPhut = "RateLimitIPMoiPhut";

    public static IReadOnlyList<string> TatCa { get; } =
    [
        SoSanBayToiDa,
        ThoiGianBayToiThieu,
        SoSanBayTrungGianToiDa,
        ThoiGianDungToiThieu,
        ThoiGianDungToiDa,
        SoNgayDatVeTruocToiThieu,
        SoNgayHuyPhieuTruocKhoiHanh,
        RateLimitTaiKhoanMoiPhut,
        RateLimitIPMoiPhut,
    ];
}
