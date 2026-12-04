using System.Text.Encodings.Web;
using AirlineBooking.BLL.HeThong;
using AirlineBooking.Common.HeThong;
using AirlineBooking.Common.Loi;

namespace AirlineBooking.Web.BaoMat;

public static class PhanHoiLoi
{
    /// <summary>Ghi nhật ký rồi trả 403 (UC8).</summary>
    public static async Task TuChoiQuyenAsync(HttpContext context, NghiepVuException? loi = null)
    {
        var nhatKy = context.RequestServices.GetRequiredService<INhatKyService>();
        var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("PhanQuyen");
        await nhatKy.GhiTuChoiAsync(
            logger, HanhDong.TuChoiQuyen, $"{context.Request.Method} {context.Request.Path}",
            NhatKyHoTro.Json(new { ip = context.DiaChiIp() }), cancellationToken: context.RequestAborted);
        await VietAsync(context, loi ?? new KhongDuQuyenException(maQuyDinh: "SE-3"));
    }

    public static Task VietAsync(HttpContext context, NghiepVuException loi)
    {
        context.Response.StatusCode = loi.MaHttp;
        if (LaAjax(context.Request))
        {
            return context.Response.WriteAsJsonAsync(new
            {
                thongBao = loi.Message,
                maQuyDinh = loi.MaQuyDinh,
                tenTruong = (loi as DuLieuKhongHopLeException)?.TenTruong,
            });
        }

        var thongBao = HtmlEncoder.Default.Encode(
            loi.MaQuyDinh is null ? loi.Message : $"{loi.Message} – {loi.MaQuyDinh}");
        var goc = context.Request.PathBase;
        context.Response.ContentType = "text/html; charset=utf-8";
        return context.Response.WriteAsync(
            $"""
            <!DOCTYPE html>
            <html lang="vi"><head><meta charset="utf-8"><title>Lỗi {loi.MaHttp}</title>
            <link rel="stylesheet" href="{goc}/lib/bootstrap/dist/css/bootstrap.min.css"></head>
            <body class="container py-5"><h1 class="h3">Lỗi {loi.MaHttp}</h1>
            <p class="text-danger">{thongBao}</p><a href="{goc}/">Về trang chủ</a></body></html>
            """);
    }

    private static bool LaAjax(HttpRequest request) =>
        request.Headers.XRequestedWith == "XMLHttpRequest"
        || request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);
}
