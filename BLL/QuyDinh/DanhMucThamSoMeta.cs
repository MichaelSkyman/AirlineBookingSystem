using AirlineBooking.Common.HeThong;

namespace AirlineBooking.BLL.QuyDinh;

public sealed record ThongTinThamSo(string TenThamSo, string Nhom, string TenHienThi, string DonVi, string MienHopLe);

public static class DanhMucThamSoMeta
{
    private static readonly IReadOnlyDictionary<string, ThongTinThamSo> Bang =
        new ThongTinThamSo[]
        {
            new(TenThamSo.SoSanBayToiDa, "QĐ1", "Số sân bay tối đa", "sân bay",
                "Số nguyên ≥ 2 và ≥ số sân bay đang hoạt động"),
            new(TenThamSo.ThoiGianBayToiThieu, "QĐ1", "Thời gian bay tối thiểu", "phút",
                "Số nguyên từ 1 đến 1.440 phút"),
            new(TenThamSo.SoSanBayTrungGianToiDa, "QĐ1", "Số sân bay trung gian tối đa", "sân bay",
                "Số nguyên từ 0 đến (số sân bay hoạt động − 2)"),
            new(TenThamSo.ThoiGianDungToiThieu, "QĐ1", "Thời gian dừng tối thiểu", "phút",
                "Số nguyên ≥ 1"),
            new(TenThamSo.ThoiGianDungToiDa, "QĐ1", "Thời gian dừng tối đa", "phút",
                "Số nguyên ≥ thời gian dừng tối thiểu"),
            new(TenThamSo.SoNgayDatVeTruocToiThieu, "QĐ3", "Thời gian chậm nhất đặt vé trước khởi hành", "ngày",
                "Số nguyên lớn hơn thời gian hủy phiếu"),
            new(TenThamSo.SoNgayHuyPhieuTruocKhoiHanh, "QĐ3", "Thời gian hủy phiếu đặt trước khởi hành", "ngày",
                "Số nguyên ≥ 0"),
            new(TenThamSo.RateLimitTaiKhoanMoiPhut, "BR-2.7", "Giới hạn lượt ghi theo tài khoản", "lần/phút",
                "Số nguyên ≥ 1"),
            new(TenThamSo.RateLimitIPMoiPhut, "BR-2.7", "Giới hạn yêu cầu ghi theo địa chỉ IP", "lần/phút",
                "Số nguyên ≥ 1"),
        }.ToDictionary(x => x.TenThamSo, x => x, StringComparer.Ordinal);

    public static ThongTinThamSo Lay(string tenThamSo) => Bang.TryGetValue(tenThamSo, out var tt)
        ? tt
        : new ThongTinThamSo(tenThamSo, "Khác", tenThamSo, "", "Số nguyên ≥ 0");
}
