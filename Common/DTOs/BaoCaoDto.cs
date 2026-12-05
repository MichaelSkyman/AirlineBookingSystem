namespace AirlineBooking.Common.DTOs;

/// <summary>Một dòng báo cáo doanh thu bán vé theo tháng (BM5.1).</summary>
public sealed record DongBaoCaoThangDto(
    string MaChuyenBay,
    int SoVe,
    decimal DoanhThu,
    decimal TiLePhanTram);

/// <summary>Một dòng báo cáo doanh thu năm (BM5.2, đủ 12 tháng).</summary>
public sealed record DongBaoCaoNamDto(
    int Thang,
    int SoChuyenBay,
    decimal DoanhThu,
    decimal TiLePhanTram);
