using AirlineBooking.BLL;
using AirlineBooking.BLL.HeThong;
using AirlineBooking.DAL;
using AirlineBooking.Web.BaoMat;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

var chuoiKetNoi = builder.Configuration.GetConnectionString("AirlineBooking");
if (string.IsNullOrWhiteSpace(chuoiKetNoi))
{
    throw new InvalidOperationException(
        "Thiếu ConnectionStrings:AirlineBooking. Đặt bằng user-secrets hoặc biến môi trường, xem README.");
}

builder.Services.AddDal(chuoiKetNoi).AddBll();

builder.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<KhoYDinh>();
builder.Services.AddScoped<IAuthContext, AuthContextHttp>();

// Development chạy được qua http; môi trường khác chỉ gửi cookie qua HTTPS (SE-4).
var cookieBaoMat = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(o =>
{
    o.IdleTimeout = TimeSpan.FromMinutes(30);
    o.Cookie.HttpOnly = true;
    o.Cookie.IsEssential = true;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.Cookie.SecurePolicy = cookieBaoMat;
});
builder.Services.AddAntiforgery(o => o.Cookie.SecurePolicy = cookieBaoMat);

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/dang-nhap";
        o.ReturnUrlParameter = "returnUrl";
        o.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        o.SlidingExpiration = true;
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Lax;
        o.Cookie.SecurePolicy = cookieBaoMat;
        o.Events.OnValidatePrincipal = CookieDangNhap.KiemTraPhienAsync;
        o.Events.OnRedirectToAccessDenied = context => PhanHoiLoi.TuChoiQuyenAsync(context.HttpContext);
    });

// Mặc định mọi trang phải đăng nhập (SE-1); trang công khai ghi rõ [AllowAnonymous].
builder.Services.AddAuthorization(o =>
    o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.Use((context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers.XFrameOptions = "DENY";
    context.Response.Headers["Referrer-Policy"] = "same-origin";
    return next(context);
});
app.UseStaticFiles();
app.UseRouting();
app.UseMiddleware<XuLyLoiNghiepVuMiddleware>();
app.UseSession();
app.UseAuthentication();
app.UseMiddleware<GioiHanIpMiddleware>();
app.UseAuthorization();

app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
