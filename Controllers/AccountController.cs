using System.Security.Claims;
using HDT_v2.Models;
using HDT_v2.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
namespace HDT_v2.Controllers;
public class AccountController(LibraryStore store) : Controller
{
    [HttpGet] public IActionResult Login(string? returnUrl=null) { ViewBag.ReturnUrl=returnUrl; return View(new LoginInput()); }
    [HttpGet] public IActionResult Register() => View(new AccountInput());
    [HttpPost,ValidateAntiForgeryToken] public IActionResult Register(AccountInput input)
    {
        if(!new EmailAddressAttribute().IsValid(input.Email)) ModelState.AddModelError(nameof(input.Email),"Vui lòng nhập email hợp lệ.");
        if(input.Password.Length<8||!input.Password.Any(char.IsLetter)||!input.Password.Any(char.IsDigit)) ModelState.AddModelError(nameof(input.Password),"Mật khẩu cần ít nhất 8 ký tự, gồm chữ và số.");
        if(input.Password!=input.ConfirmPassword) ModelState.AddModelError(nameof(input.ConfirmPassword),"Mật khẩu xác nhận chưa khớp.");
        if(!ModelState.IsValid)return View(input);
        if(!store.RegisterReader(input)){ModelState.AddModelError("","Tên đăng nhập hoặc email đã được sử dụng.");return View(input);}
        TempData["Message"]="Đăng ký thành công. Bạn có thể đăng nhập bằng tài khoản vừa tạo.";
        return RedirectToAction(nameof(Login));
    }
    [HttpGet] public IActionResult ForgotPassword() => View();
    [HttpPost,ValidateAntiForgeryToken] public IActionResult ForgotPassword(string email)
    {
        // Email delivery is not configured in this project. Do not reveal whether an account exists.
        TempData["Message"]="Nếu email thuộc tài khoản thư viện, vui lòng mang thẻ sinh viên đến quầy Thủ thư để xác minh và đặt lại mật khẩu.";
        return RedirectToAction(nameof(ForgotPassword));
    }
    [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> Login(LoginInput input,string? returnUrl=null)
    {
        var account=store.Authenticate(input.Username,input.Password);
        if(account is null) { ModelState.AddModelError("","Tên đăng nhập hoặc mật khẩu không đúng."); return View(input); }
        var claims=new List<Claim>{new(ClaimTypes.Name,account.Username),new("FullName",account.Name),new(ClaimTypes.Role,account.Role),new("LibraryCode",account.Code)};
        claims.AddRange(LibraryPermissions.Effective(account).Select(permission=>new Claim("LibraryPermission",permission)));
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,new ClaimsPrincipal(new ClaimsIdentity(claims,CookieAuthenticationDefaults.AuthenticationScheme)),new AuthenticationProperties{IsPersistent=false});
        var defaultUrl=account.Role==Roles.Reader?Url.Action("Explore","Reader"):account.Role==Roles.Admin?Url.Action("Index","Admin"):LibraryPermissions.Effective(account).Contains("reports")?Url.Action("Dashboard","Librarian"):LibraryPermissions.Effective(account).Contains("catalog")?Url.Action("Catalog","Librarian"):LibraryPermissions.Effective(account).Contains("readers")?Url.Action("Readers","Librarian"):LibraryPermissions.Effective(account).Contains("circulation")?Url.Action("Issue","Librarian"):LibraryPermissions.Effective(account).Contains("stock")?Url.Action("Stock","Librarian"):Url.Action("Denied","Account");
        store.Log(account.Username,"Đăng nhập"); return LocalRedirect(returnUrl??defaultUrl!);
    }
    [HttpPost,Authorize,ValidateAntiForgeryToken] public async Task<IActionResult> Logout() { store.Log(User.Identity?.Name??"?","Đăng xuất"); await HttpContext.SignOutAsync(); return RedirectToAction("Index","Home"); }
    public IActionResult Denied()=>View();
}
