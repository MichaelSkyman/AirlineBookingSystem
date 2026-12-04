using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace AirlineBooking.BLL.HeThong;

public static class NhatKyHoTro
{
    private static readonly JsonSerializerOptions TuyChon = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Chuỗi JSON cho GiaTriCu/GiaTriMoi. Không đưa mật khẩu, chuỗi băm vào đây.</summary>
    public static string Json(object giaTri) => JsonSerializer.Serialize(giaTri, TuyChon);

    /// <summary>Cắt cho vừa cột NHATKY.DoiTuong (dùng khi chuỗi đến từ người dùng).</summary>
    public static string DoiTuong(string giaTri) =>
        giaTri.Length <= NhatKyService.DoDaiToiDa ? giaTri : giaTri[..NhatKyService.DoDaiToiDa];

    /// <summary>
    /// Ghi nhật ký cho yêu cầu bị từ chối (đăng nhập sai, 403, 429). Gọi ngoài giao dịch nghiệp vụ.
    /// Lỗi ghi nhật ký không được biến việc từ chối thành chấp nhận hay lỗi 500, chỉ ghi ILogger.
    /// </summary>
    public static async Task GhiTuChoiAsync(
        this INhatKyService nhatKy,
        ILogger logger,
        string hanhDong,
        string doiTuong,
        string? giaTriMoi = null,
        int? maNguoiDung = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await nhatKy.GhiAsync(
                hanhDong, DoiTuong(doiTuong), giaTriMoi: giaTriMoi, maNguoiDung: maNguoiDung,
                cancellationToken: cancellationToken);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            logger.LogError(e, "Không ghi được nhật ký {HanhDong}.", hanhDong);
        }
    }
}
