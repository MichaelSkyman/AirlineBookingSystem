using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.HangSo;

namespace AirlineBooking.Web.Models;

public sealed class TraCuuViewModel
{
    public string? MaChuyenBay { get; set; }
    public bool ChiConGhe { get; set; }
    public bool BaoGomDaKhoiHanh { get; set; }
    public int SoNgayDatVeTruoc { get; set; }
    public ChiTietTraCuuDto? ChiTiet { get; set; }

    public bool ChoPhepBan(int soGheTrong, DateTime khoiHanh) =>
        CoQuyenBanDatVe && soGheTrong > 0 && khoiHanh > ThoiDiemHienTai;

    public bool ChoPhepDat(int soGheTrong, DateTime khoiHanh) =>
        ChoPhepBan(soGheTrong, khoiHanh) &&
        DateOnly.FromDateTime(khoiHanh).DayNumber - DateOnly.FromDateTime(ThoiDiemHienTai).DayNumber >= SoNgayDatVeTruoc;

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

    public IReadOnlyDictionary<string,string> CanhBaoHanDat { get; set; } = new Dictionary<string,string>();

    public bool CoQuyenBanDatVe { get; set; }

    public DateTime ThoiDiemHienTai { get; set; }
}
