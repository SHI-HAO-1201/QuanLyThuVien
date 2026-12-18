using HDT_v2.Services;
using Microsoft.AspNetCore.Mvc;
namespace HDT_v2.Controllers;
public class HomeController(LibraryStore store) : Controller
{
    public IActionResult Index() { ViewBag.Books = store.Books.Take(4); return View(); }
    public IActionResult Privacy() => View();
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)] public IActionResult Error() => View();
}
