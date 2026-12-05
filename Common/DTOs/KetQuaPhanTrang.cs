namespace AirlineBooking.Common.DTOs;

/// <summary>Kết quả phân trang dùng chung cho tra cứu và danh sách.</summary>
public sealed record KetQuaPhanTrang<T>(
    IReadOnlyList<T> DanhSach,
    int TongSoDong,
    int TrangHienTai,
    int KichThuocTrang)
{
    public int TongSoTrang => KichThuocTrang <= 0
        ? 0
        : (int)Math.Ceiling((double)TongSoDong / KichThuocTrang);
}
