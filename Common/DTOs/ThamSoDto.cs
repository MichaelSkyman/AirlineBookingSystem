namespace AirlineBooking.Common.DTOs;

/// <summary>Một dòng bảng THAMSO, kèm RowVersion để kiểm tra tranh chấp khi cập nhật.</summary>
public sealed record ThamSoDto(
    string TenThamSo,
    int GiaTri,
    string? MoTa,
    byte[] RowVersion);
