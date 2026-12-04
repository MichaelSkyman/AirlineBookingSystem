using AirlineBooking.BLL;
using AirlineBooking.BLL.HeThong;
using AirlineBooking.DAL;
using AirlineBooking.Web.BaoMat;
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

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(o =>
{
    o.IdleTimeout = TimeSpan.FromMinutes(30);
    o.Cookie.HttpOnly = true;
    o.Cookie.IsEssential = true;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
});

if (!builder.Environment.IsDevelopment())
{
    throw new InvalidOperationException("Chưa có đăng nhập thật; bản này chỉ chạy ở môi trường Development.");
}

builder.Services.AddScoped<IAuthContext, AuthContextStub>();

var app = builder.Build();

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthorization();

app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
