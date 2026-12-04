using AirlineBooking.Common.HeThong;

namespace AirlineBooking.DAL.HeThong;

/// <summary>NHATKY chỉ thêm, không sửa, không xóa.</summary>
public interface INhatKyRepository
{
    Task ThemAsync(BanGhiNhatKy banGhi, CancellationToken ct = default);
}
