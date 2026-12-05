using AirlineBooking.BLL.GiaoDich;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Loi;

namespace AirlineBooking.Tests.BLL;

public class QuyTacHanhKhachTests
{
    private static readonly YeuCauGiaoDichDto HopLe = new("TV401", "HV1", " Nguyễn Ánh ", "012345678", "0123456789");

    [Theory]
    [InlineData("012345678")]
    [InlineData("000123456789")]
    public void HopLe_TrimHoTenVaGiuSoKhongDau(string cmnd)
    {
        var hanhKhach = QuyTacHanhKhach.KiemTraVaChuanHoa(HopLe with { CMND = cmnd });
        Assert.Equal(new HanhKhachDto("Nguyễn Ánh", cmnd, "0123456789"), hanhKhach);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(100, true)]
    [InlineData(101, false)]
    public void HoTen_BienDoDaiSauTrim(int doDai, bool hopLe)
    {
        var hoTen = new string('Á', doDai);
        var yeuCau = HopLe with { HoTenHanhKhach = $"  {hoTen}  " };
        if (hopLe)
        {
            Assert.Equal(hoTen, QuyTacHanhKhach.KiemTraVaChuanHoa(yeuCau).HoTenHanhKhach);
        }
        else
        {
            XacNhanLoi(yeuCau, nameof(yeuCau.HoTenHanhKhach));
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t\u00a0 ")]
    public void HoTen_Thieu(string? hoTen) =>
        XacNhanLoi(HopLe with { HoTenHanhKhach = hoTen }, nameof(HopLe.HoTenHanhKhach));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("01234567")]
    [InlineData("0123456789")]
    [InlineData("01234567890")]
    [InlineData("0123456789012")]
    [InlineData("01234567A")]
    [InlineData("01234567\u0661")]
    [InlineData("012345678 ")]
    public void Cmnd_SaiDinhDang(string? cmnd) => XacNhanLoi(HopLe with { CMND = cmnd }, nameof(HopLe.CMND));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("012345678")]
    [InlineData("01234567890")]
    [InlineData("1123456789")]
    [InlineData("012345678\uff11")]
    [InlineData("01234567-9")]
    public void DienThoai_SaiDinhDang(string? dienThoai) =>
        XacNhanLoi(HopLe with { DienThoai = dienThoai }, nameof(HopLe.DienThoai));

    private static void XacNhanLoi(YeuCauGiaoDichDto yeuCau, string truong)
    {
        var loi = Assert.Throws<DuLieuKhongHopLeException>(() => QuyTacHanhKhach.KiemTraVaChuanHoa(yeuCau));
        Assert.Equal(400, loi.MaHttp);
        Assert.Equal(truong, loi.TenTruong);
    }
}
