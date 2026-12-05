using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Enums;

namespace AirlineBooking.Tests.Common;

public class TrangThaiPhieuDatTests
{
    [Theory]
    [InlineData(TrangThaiPhieuDat.DangCho, "Chờ xuất vé")]
    [InlineData(TrangThaiPhieuDat.DaXuatVe, "Đã xuất vé")]
    [InlineData(TrangThaiPhieuDat.DaHuy, "Đã hủy")]
    public void TenHienThi_DungTrangThai(TrangThaiPhieuDat trangThai, string kyVong)
    {
        Assert.Equal(kyVong, trangThai.TenHienThi());
    }

    [Fact]
    public void KetQuaPhanTrang_TinhTongSoTrangDung()
    {
        var kq = new KetQuaPhanTrang<string>(["a", "b"], TongSoDong: 45, TrangHienTai: 1, KichThuocTrang: 20);

        Assert.Equal(3, kq.TongSoTrang);
    }
}
