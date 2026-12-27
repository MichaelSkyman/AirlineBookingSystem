using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Loi;

namespace AirlineBooking.Web.BaoMat;

// Một tiến trình. Không tự nhận mã lạ, ngay cả sau khi khởi động lại.
public sealed class KhoYDinh(TimeProvider time)
{
    private readonly Dictionary<string, Muc> _ds = new();
    private readonly byte[] _key = RandomNumberGenerator.GetBytes(32);
    private readonly object _gate = new();

    private enum TrangThai { Nhap, Xem, DangGhi, Xong, Dong, ChuaRo }
    private sealed class Muc(string chu, bool dat, ChuyenHangGiaoDichDto gia, DateTime? hanXuat, DateTimeOffset han)
    {
        internal readonly DateTime? HanXuat = hanXuat;
        internal readonly string Chu = chu;
        internal readonly bool Dat = dat;
        internal readonly ChuyenHangGiaoDichDto Gia = gia;
        internal DateTimeOffset Han = han;
        internal TrangThai Thai;
        internal byte[]? Dau;
        internal string[]? Ma;
    }

    private static string Chu(ClaimsPrincipal user)
    {
        var id = user.FindFirstValue(ClaimTypes.NameIdentifier);
        var phien = user.FindFirstValue("lan_dang_nhap");
        if (id == null || string.IsNullOrEmpty(phien))
            throw new DuLieuKhongHopLeException("Vui lòng đăng nhập lại để xác nhận giao dịch.");
        return id + ":" + phien;
    }

    public string Cap(ClaimsPrincipal user, bool dat, ChuyenHangGiaoDichDto gia, DateTime? hanXuat)
    {
        var chu = Chu(user);
        lock (_gate)
        {
            var now = time.GetUtcNow();
            foreach (var k in _ds.Where(x => x.Value.Han <= now && x.Value.Thai != TrangThai.DangGhi)
                         .Select(x => x.Key).ToArray()) _ds.Remove(k);
            if (_ds.Count >= 8192 || _ds.Values.Count(i => i.Chu == chu && i.Thai == TrangThai.Nhap) >= 128)
                throw new QuaTanSuatException("Quá nhiều biểu mẫu đang mở. Vui lòng thử lại sau.");
            var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            _ds.Add(id,new Muc(chu,dat,gia,hanXuat,now.AddMinutes(10)));
            return id;
        }
    }

    private Muc Doc(string? id, ClaimsPrincipal user, bool dat)
    {
        if (id?.Length != 64 || !_ds.TryGetValue(id, out var m) || m.Chu != Chu(user) || m.Dat != dat)
            throw new DuLieuKhongHopLeException("Không nhận diện được biểu mẫu. Kiểm tra chứng từ trước khi mở giao dịch mới.");
        if (m.Thai == TrangThai.DangGhi) throw new XungDotException("Giao dịch đang xử lý. Vui lòng chờ.");
        if (m.Thai == TrangThai.ChuaRo) throw new XungDotException("Chưa rõ kết quả. Hãy đối soát chứng từ trước khi tiếp tục.");
        if (m.Han <= time.GetUtcNow() || m.Thai == TrangThai.Dong) throw new HetHan();
        return m;
    }

    public sealed class HetHan() : NghiepVuException("Biểu mẫu đã đóng hoặc hết hạn. Hãy kiểm tra chứng từ trước khi mở lại.")
    {
        public override int MaHttp => 410;
    }

    public void DongDeSua(string id, ClaimsPrincipal user, bool dat)
    {
        lock (_gate)
        {
            var m = Doc(id,user,dat);
            if (m.Thai != TrangThai.Xem) throw new XungDotException("Không thể sửa biểu mẫu đã xử lý.");
            m.Thai = TrangThai.Dong;
        }
    }

    public (ChuyenHangGiaoDichDto Gia, DateTime? HanXuat) BaoGia(string? id, ClaimsPrincipal user, bool dat)
    {
        lock (_gate) { var m = Doc(id,user,dat); return (m.Gia,m.HanXuat); }
    }

    public string DoiHangNhap(string id, ClaimsPrincipal user, bool dat, ChuyenHangGiaoDichDto gia, DateTime? hanXuat)
    {
        lock (_gate)
        {
            var cu = Doc(id, user, dat);
            if (cu.Thai != TrangThai.Nhap)
                throw new XungDotException("Chỉ có thể đổi hạng trước khi xem lại giao dịch.");
            var moi = Cap(user, dat, gia, hanXuat);
            cu.Thai = TrangThai.Dong;
            return moi;
        }
    }

    public string[]? BatDau(string id, ClaimsPrincipal user, bool dat, HanhKhachDto[] khach, string? cach, bool xem, bool thuHoi = false)
    {
        var dau = HMACSHA256.HashData(_key, JsonSerializer.SerializeToUtf8Bytes(new { id, dat, khach, cach }));
        lock (_gate)
        {
            var m = Doc(id,user,dat);
            if (m.Dau != null && !CryptographicOperations.FixedTimeEquals(dau,m.Dau))
                throw new XungDotException("Nội dung đã thay đổi. Hãy kiểm tra giao dịch và mở biểu mẫu mới.");
            if (m.Thai == TrangThai.Xong) return m.Ma!;
            if (xem)
            {
                m.Dau = dau;
                // Đọc SQL xong mới phân xử với POST lưu/song song. Không đóng mục đang ghi hoặc đã xong.
                m.Thai = thuHoi ? TrangThai.Dong : TrangThai.Xem;
                return null;
            }
            if (m.Thai != TrangThai.Xem) throw new DuLieuKhongHopLeException("Hãy xem lại thông tin trước khi xác nhận.");
            m.Thai = TrangThai.DangGhi;
            return null;
        }
    }

    public void KetThuc(string id, string[]? ma, bool chuaRo = false)
    {
        lock (_gate)
        {
            var m = _ds[id];
            if (m.Thai != TrangThai.DangGhi) throw new InvalidOperationException();
            m.Ma = ma;
            m.Thai = ma != null ? TrangThai.Xong : chuaRo ? TrangThai.ChuaRo : TrangThai.Dong;
            m.Han = time.GetUtcNow().AddMinutes(30);
        }
    }

    public string DauPhieu(ClaimsPrincipal user, string maPhieu)
        => Convert.ToHexString(HMACSHA256.HashData(_key,
            JsonSerializer.SerializeToUtf8Bytes(new { xuat = maPhieu, chu = Chu(user) })));

    public string[] CungLan(ClaimsPrincipal user, string ma)
    {
        if (!user.HasClaim(c => c.Type == "lan_dang_nhap")) return [];
        var chu = Chu(user);
        lock (_gate)
            return _ds.Values.FirstOrDefault(m => m.Chu == chu && m.Han > time.GetUtcNow()
                && m.Ma?.Contains(ma) == true)?.Ma ?? [];
    }
}
