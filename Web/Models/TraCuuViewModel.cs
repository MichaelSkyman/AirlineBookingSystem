using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.HangSo;

namespace AirlineBooking.Web.Models;

public sealed class TraCuuViewModel
{
    public string? MaSanBayDi { get; set; }

    public string? MaSanBayDen { get; set; }

    public DateTime? TuNgay { get; set; }

    public DateTime? DenNgay { get; set; }

    public string? MaHangVe { get; set; }

    public int Trang { get; set; } = 1;

    public IReadOnlyList<SanBayDto> SanBays { get; set; } = [];

    public IReadOnlyList<HangVeDto> HangVes { get; set; } = [];

    public KetQuaPhanTrang<KetQuaTraCuuChuyenBay> KetQua { get; set; } =
        new([], 0, 1, HangSoChung.TraCuu.SoDongMoiTrang);

    public bool CoQuyenBanDatVe { get; set; }

    public DateTime ThoiDiemHienTai { get; set; }
}
