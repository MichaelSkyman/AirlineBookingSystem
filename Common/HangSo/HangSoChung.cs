namespace AirlineBooking.Common.HangSo;

/// <summary>Hằng số nghiệp vụ, định dạng và phân trang dùng chung toàn hệ thống.</summary>
public static class HangSoChung
{
    public static class HangVeMacDinh
    {
        public const string Hang1 = "HV1";
        public const string Hang2 = "HV2";
    }

    public static class TienToMa
    {
        public const string PhieuDatCho = "PD";
        public const string Ve = "VE";
    }

    public static class TraCuu
    {
        public const int SoDongMoiTrang = 20;
        public const int SoNgayMacDinh = 30;
        public const int ThoiGianChoTruyVanGiay = 10;
    }

    public static class DinhDang
    {
        public const string Ngay = "dd/MM/yyyy";
        public const string NgayGio = "dd/MM/yyyy HH:mm";
        public const string NgayGioDayDu = "dd/MM/yyyy HH:mm:ss";
    }
}
