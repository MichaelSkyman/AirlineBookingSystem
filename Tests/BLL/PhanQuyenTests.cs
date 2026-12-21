using AirlineBooking.Common.BaoMat;

namespace AirlineBooking.Tests.BLL;

/// <summary>Đối chiếu từng ô ma trận quyền ở SRS mục 5.5.</summary>
public class PhanQuyenTests
{
    [Theory]
    //          nhóm quyền                    bán vé  điều hành  quản lý  quản trị
    [InlineData(PhanQuyen.NhanLichBay, false, true, true, false)]
    [InlineData(PhanQuyen.BanVeDatVe, true, false, true, false)]
    [InlineData(PhanQuyen.TraCuu, true, true, true, false)]
    [InlineData(PhanQuyen.BaoCao, false, false, true, false)]
    [InlineData(PhanQuyen.QuanTriTaiKhoan, false, false, false, true)]
    public void MaTranQuyen(string nhom, bool banVe, bool dieuHanh, bool quanLy, bool quanTri)
    {
        Assert.Equal(banVe, PhanQuyen.DuocPhep(VaiTro.NhanVienBanVe, nhom));
        Assert.Equal(dieuHanh, PhanQuyen.DuocPhep(VaiTro.NhanVienDieuHanh, nhom));
        Assert.Equal(quanLy, PhanQuyen.DuocPhep(VaiTro.QuanLy, nhom));
        Assert.Equal(quanTri, PhanQuyen.DuocPhep(VaiTro.QuanTriHeThong, nhom));
        Assert.False(PhanQuyen.DuocPhep(null, nhom));
    }

    [Fact]
    public void MoiVaiTroCoTenHienThiVaItNhatMotChucNang()
    {
        foreach (var vaiTro in VaiTro.TatCa)
        {
            Assert.NotEqual(vaiTro, PhanQuyen.TenVaiTro(vaiTro));
            Assert.Contains(PhanQuyen.DanhSach, c => PhanQuyen.DuocPhep(vaiTro, c.NhomVaiTro));
        }
    }

    [Fact]
    public void MoiChucNangCoMaDinhDanhDuyNhat_BaoCaoVaQuyDinhPhanBiet()
    {
        var danhSachMa = PhanQuyen.DanhSach.Select(c => c.Ma).ToList();

        Assert.All(danhSachMa, ma => Assert.False(string.IsNullOrWhiteSpace(ma)));
        Assert.Equal(danhSachMa.Count, danhSachMa.Distinct(StringComparer.Ordinal).Count());

        var baoCao = Assert.Single(PhanQuyen.DanhSach, c => c.Ma == MaChucNang.BaoCao);
        var quyDinh = Assert.Single(PhanQuyen.DanhSach, c => c.Ma == MaChucNang.QuyDinh);
        Assert.NotEqual(baoCao.Ma, quyDinh.Ma);
    }
}
