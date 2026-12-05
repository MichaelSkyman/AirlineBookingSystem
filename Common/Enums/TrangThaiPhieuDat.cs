namespace AirlineBooking.Common.Enums;

/// <summary>Trạng thái phiếu đặt chỗ (khớp CHECK TrangThai IN (1, 2, 3) trong PHIEUDATCHO).</summary>
public enum TrangThaiPhieuDat : byte
{
    DangCho = 1,
    DaXuatVe = 2,
    DaHuy = 3,
}

public static class TrangThaiPhieuDatExtensions
{
    public static string TenHienThi(this TrangThaiPhieuDat trangThai) => trangThai switch
    {
        TrangThaiPhieuDat.DangCho => "Chờ xuất vé",
        TrangThaiPhieuDat.DaXuatVe => "Đã xuất vé",
        TrangThaiPhieuDat.DaHuy => "Đã hủy",
        _ => trangThai.ToString(),
    };
}
