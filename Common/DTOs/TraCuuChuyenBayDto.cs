using AirlineBooking.Common.HangSo;

namespace AirlineBooking.Common.DTOs;

/// <summary>Điều kiện lọc tra cứu chuyến bay (BM4).</summary>
public sealed record DieuKienTraCuuChuyenBay(
    string? MaSanBayDi = null,
    string? MaSanBayDen = null,
    DateTime? TuNgay = null,
    DateTime? DenNgay = null,
    string? MaHangVe = null,
    int Trang = 1,
    int KichThuocTrang = HangSoChung.TraCuu.SoDongMoiTrang,
    string? MaChuyenBay = null,
    bool ChiConGhe = false,
    bool BaoGomDaKhoiHanh = false,
    DateTime? KhoiHanhSau = null);

/// <summary>Một dòng kết quả tra cứu chuyến bay (BM4).</summary>
public sealed record KetQuaTraCuuChuyenBay(
    string MaChuyenBay,
    string MaSanBayDi,
    string TenSanBayDi,
    string MaSanBayDen,
    string TenSanBayDen,
    DateTime NgayGioKhoiHanh,
    int ThoiGianBay,
    decimal DonGia,
    int TongSoGhe,
    int SoGheDaBan,
    int SoGheDangDat,
    int SoGheTrong);

public sealed record HangVeTraCuuDto(
    string MaHangVe, string TenHangVe, bool DangHoatDong,
    int TongSoGhe, int SoGheDaBan, int SoGheDangDat, decimal GiaVe)
{
    public int SoGheTrong => TongSoGhe - SoGheDaBan - SoGheDangDat;
}

public sealed record SanBayTrungGianTraCuuDto(
    string MaSanBay, string TenSanBay, byte ThuTuDung, int ThoiGianDung, string? GhiChu);

public sealed record ChiTietTraCuuDto(
    KetQuaTraCuuChuyenBay ChuyenBay,
    IReadOnlyList<HangVeTraCuuDto> HangVes,
    IReadOnlyList<SanBayTrungGianTraCuuDto> SanBayTrungGian);
