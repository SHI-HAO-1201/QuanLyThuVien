using HDT_v2.Models;
using HDT_v2.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace HDT_v2.Controllers;
[Authorize]
public class LibraryController(LibraryStore store) : Controller
{
    public IActionResult Index(string section="overview",string? q=null)
    {
        var role=User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value??"";
        if(role==Roles.Reader)return RedirectToAction("Explore","Reader");
        if(role==Roles.Librarian)return RedirectToAction("Dashboard","Librarian");
        if(role==Roles.Admin)return RedirectToAction("Index","Admin");
        var allowed=section switch {"books"=>true,"myloans"=>role==Roles.Reader,"booksmanage"=>role!=Roles.Reader,"readers"=>role!=Roles.Reader,"circulation"=>role!=Roles.Reader,"reports"=>role!=Roles.Reader,"accounts" or "logs"=>role==Roles.Admin,_=>true};
        if(!allowed) return Forbid();
        var books=store.Books.AsEnumerable(); if(!string.IsNullOrWhiteSpace(q)) books=books.Where(b=>$"{b.Title} {b.Author} {b.Category} {b.Id}".Contains(q,StringComparison.OrdinalIgnoreCase));
        var model=new WorkspaceModel{Section=section,Query=q??"",UserName=User.FindFirst("FullName")?.Value??User.Identity?.Name??"",UserRole=role,Books=books.ToList(),Accounts=store.Accounts.ToList(),Loans=role==Roles.Reader?store.Loans.Where(x=>x.Reader==User.Identity!.Name).ToList():store.Loans.ToList(),Reservations=store.Reservations.ToList(),Logs=store.Logs.ToList()};
        return View(model);
    }
    [HttpPost,ValidateAntiForgeryToken,Authorize(Roles=Roles.Admin+","+Roles.Librarian,Policy="LibraryPermission:catalog")] public IActionResult AddBook(BookInput input) { if(store.AddBook(input))store.Log(User.Identity!.Name!,"Thêm tài liệu: "+input.Title); TempData["Message"]="Đã lưu tài liệu mới."; return RedirectToAction(nameof(Index),new{section="booksmanage"}); }
    [HttpPost,ValidateAntiForgeryToken,Authorize(Roles=Roles.Admin,Policy="LibraryPermission:accounts")] public IActionResult AddAccount(AccountInput input) { if(!store.AddAccount(input))TempData["Message"]="Không thể tạo tài khoản. Kiểm tra tên đăng nhập duy nhất và mật khẩu tối thiểu 8 ký tự."; else {store.Log(User.Identity!.Name!,"Tạo tài khoản: "+input.Username);TempData["Message"]="Đã tạo tài khoản.";} return RedirectToAction(nameof(Index),new{section="accounts"}); }
    [HttpPost,ValidateAntiForgeryToken,Authorize(Roles=Roles.Reader)] public IActionResult Borrow(string bookId) { var ok=store.AddReservation(User.Identity!.Name!,bookId);store.Log(User.Identity!.Name!,ok?"Đặt trước tài liệu "+bookId:"Đặt trước tài liệu không thành công "+bookId);TempData["Message"]=ok?"Đã gửi yêu cầu đặt trước. Hãy theo dõi trạng thái và đến quầy nhận khi thư viện chuyển sang Sẵn sàng nhận.":"Không thể đặt trước tài liệu này. Có thể bạn đã có yêu cầu hoặc đang mượn cuốn sách.";return RedirectToAction(nameof(Index),new{section="books"}); }
    [HttpPost,ValidateAntiForgeryToken,Authorize(Roles=Roles.Admin+","+Roles.Librarian,Policy="LibraryPermission:circulation")] public IActionResult Return(string copyId) { var loan=store.Loans.FirstOrDefault(x=>x.CopyId==copyId&&x.Returned==null);if(loan is null){TempData["Message"]="Không tìm thấy lượt mượn đang mở.";return RedirectToAction(nameof(Index),new{section="circulation"});}if(loan.Due.Date<DateTime.Today&&!User.HasClaim("LibraryPermission","fines")){TempData["Message"]="Tài khoản chưa được cấp quyền xử lý phí phạt.";return RedirectToAction(nameof(Index),new{section="circulation"});}var ok=store.Return(copyId);store.Log(User.Identity!.Name!,"Nhận trả bản sao "+copyId);TempData["Message"]=ok?"Đã ghi nhận trả tài liệu.":"Không tìm thấy lượt mượn đang mở.";return RedirectToAction(nameof(Index),new{section="circulation"}); }
    [HttpPost,ValidateAntiForgeryToken,Authorize(Roles=Roles.Reader)] public IActionResult Renew(string copyId) { var ok=store.Renew(User.Identity!.Name!,copyId); TempData["Message"]=ok?"Gia hạn thành công thêm 7 ngày.":"Không thể gia hạn (quá hạn hoặc đã dùng hết 2 lượt)."; return RedirectToAction(nameof(Index),new{section="myloans"}); }
    [HttpPost,ValidateAntiForgeryToken,Authorize(Roles=Roles.Admin+","+Roles.Librarian,Policy="LibraryPermission:circulation")] public IActionResult MarkReservationReady(string id) { var ok=store.MarkReservationReady(id);store.Log(User.Identity!.Name!,ok?"Chuyển yêu cầu "+id+" sang sẵn sàng nhận":"Không thể xử lý yêu cầu "+id);TempData["Message"]=ok?"Đã giữ một bản sao và chuyển yêu cầu sang Sẵn sàng nhận (giữ trong 3 ngày).":"Chưa có bản sẵn sàng hoặc độc giả đã đạt giới hạn mượn.";return RedirectToAction(nameof(Index),new{section="circulation"}); }
    [HttpPost,ValidateAntiForgeryToken,Authorize(Roles=Roles.Admin+","+Roles.Librarian,Policy="LibraryPermission:circulation")] public IActionResult FulfillReservation(string id) { var ok=store.FulfillReservation(id);store.Log(User.Identity!.Name!,ok?"Giao tài liệu theo yêu cầu "+id:"Không thể giao tài liệu theo yêu cầu "+id);TempData["Message"]=ok?"Đã ghi nhận nhận sách tại quầy.":"Yêu cầu không còn ở trạng thái Sẵn sàng nhận.";return RedirectToAction(nameof(Index),new{section="circulation"}); }
}
