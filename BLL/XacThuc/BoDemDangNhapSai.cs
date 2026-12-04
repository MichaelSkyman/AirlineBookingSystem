namespace AirlineBooking.BLL.XacThuc;

/// <summary>
/// Đếm đăng nhập sai liên tiếp theo tên đăng nhập, trong bộ nhớ (một tiến trình). Sai đủ số lần thì khóa tạm.
/// Lượt đang kiểm tra mật khẩu cũng được tính chỗ, để gửi nhiều yêu cầu song song không vượt được ngưỡng.
/// </summary>
public sealed class BoDemDangNhapSai(TimeProvider thoiGian)
{
    public const int SoLanSaiToiDa = 5;
    public static readonly TimeSpan ThoiGianKhoa = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan ThoiGianGiu = TimeSpan.FromDays(1);
    private const int NguongDonDep = 10_000;

    private sealed class TrangThai
    {
        public int SoLanSai;
        public int DangKiemTra;
        public DateTimeOffset KhoaDen;
        public DateTimeOffset LanCuoi;
    }

    private readonly Dictionary<string, TrangThai> _bang = new(StringComparer.Ordinal);
    private readonly object _khoa = new();

    public static string Khoa(string tenDangNhap) => tenDangNhap.Trim().ToLowerInvariant();

    /// <summary>
    /// Giữ chỗ cho một lượt thử. Trả false nếu đang khóa. Sau khi trả true phải gọi đúng một trong
    /// GhiThanhCong, GhiThatBai hoặc Huy.
    /// </summary>
    public bool TryBatDau(string khoa, out TimeSpan conLai)
    {
        lock (_khoa)
        {
            var bayGio = thoiGian.GetUtcNow();
            DonDep(bayGio);
            var t = Lay(khoa);
            t.LanCuoi = bayGio;
            conLai = TimeSpan.Zero;
            if (t.KhoaDen > bayGio)
            {
                conLai = t.KhoaDen - bayGio;
                return false;
            }

            if (t.SoLanSai + t.DangKiemTra >= SoLanSaiToiDa)
            {
                return false;
            }

            t.DangKiemTra++;
            return true;
        }
    }

    public void GhiThanhCong(string khoa)
    {
        lock (_khoa)
        {
            var t = Lay(khoa);
            t.DangKiemTra = Math.Max(0, t.DangKiemTra - 1);
            t.SoLanSai = 0;
            t.KhoaDen = default;
        }
    }

    /// <returns>true nếu lượt sai này làm tài khoản bị khóa.</returns>
    public bool GhiThatBai(string khoa)
    {
        lock (_khoa)
        {
            var bayGio = thoiGian.GetUtcNow();
            var t = Lay(khoa);
            t.DangKiemTra = Math.Max(0, t.DangKiemTra - 1);
            t.LanCuoi = bayGio;
            if (++t.SoLanSai < SoLanSaiToiDa)
            {
                return false;
            }

            t.SoLanSai = 0;
            t.KhoaDen = bayGio + ThoiGianKhoa;
            return true;
        }
    }

    /// <summary>Lượt thử bị bỏ dở do lỗi kỹ thuật: trả chỗ, không tính là sai.</summary>
    public void Huy(string khoa)
    {
        lock (_khoa)
        {
            var t = Lay(khoa);
            t.DangKiemTra = Math.Max(0, t.DangKiemTra - 1);
        }
    }

    /// <summary>Xóa khóa tạm, dùng khi quản trị mở khóa hoặc đặt lại mật khẩu.</summary>
    public void Xoa(string tenDangNhap)
    {
        lock (_khoa)
        {
            _bang.Remove(Khoa(tenDangNhap));
        }
    }

    private TrangThai Lay(string khoa)
    {
        if (!_bang.TryGetValue(khoa, out var t))
        {
            _bang[khoa] = t = new TrangThai();
        }

        return t;
    }

    private void DonDep(DateTimeOffset bayGio)
    {
        if (_bang.Count < NguongDonDep)
        {
            return;
        }

        foreach (var (khoa, t) in _bang)
        {
            if (t.DangKiemTra == 0 && t.KhoaDen <= bayGio && bayGio - t.LanCuoi > ThoiGianGiu)
            {
                _bang.Remove(khoa);
            }
        }
    }
}
