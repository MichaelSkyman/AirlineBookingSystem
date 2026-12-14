using AirlineBooking.BLL.HeThong;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.Loi;
using AirlineBooking.DAL.GiaoDich;

namespace AirlineBooking.BLL.GiaoDich;

public sealed class HuyPhieuQuaHanService(HuyPhieuQuaHanRepository repository, IAuthContext auth)
{
    public const string VaiTroDuocQuet = VaiTro.QuanTriHeThong + "," + VaiTro.QuanLy;

    public Task<int> QuetAsync(CancellationToken ct)
    {
        if (!auth.DaDangNhap || auth.MaNguoiDung is not int ma
            || !PhanQuyen.DuocPhep(auth.VaiTro, VaiTroDuocQuet))
        {
            throw new KhongDuQuyenException();
        }

        return repository.QuetAsync(ma, ct);
    }
}
