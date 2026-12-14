using Microsoft.AspNetCore.Mvc;

namespace AirlineBooking.Web.Controllers;

public sealed class TroGiupController : Controller
{
    [HttpGet("tro-giup")]
    public IActionResult Index() => View();
}
