using HDT_v2.Models;
using HDT_v2.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HDT_v2.Controllers;

[Authorize(Roles=Roles.Librarian+","+Roles.Admin)]
public class LibrarianController(LibraryStore store) : Controller
{
    [Authorize(Policy="LibraryPermission:reports")] public IActionResult Dashboard()
    {
        ViewBag.Menu="Dashboard";var loans=store.Loans.Where(x=>x.Returned is null).ToList();
        return View(new LibrarianDashboardModel{Titles=store.Books.Count,Readers=store.Accounts.Count(x=>x.Role==Roles.Reader&&!x.Locked),ActiveLoans=loans.Count,Overdue=loans.Count(x=>x.Due.Date<DateTime.Today),RecentActivity=store.Logs.Take(8).ToList(),Requests=store.Reservations.Where(x=>x.Status is "Chờ xử lý" or "Đang chờ tài liệu" or "Sẵn sàng nhận").ToList(),Accounts=store.Accounts.ToList(),Books=store.Books.ToList()});
    }

    [Authorize(Policy="LibraryPermission:catalog")] public IActionResult Catalog(string? q)
    {
        ViewBag.Menu="Catalog";var books=store.Books.AsEnumerable();if(!string.IsNullOrWhiteSpace(q))books=books.Where(b=>$"{b.Id} {b.Title} {b.Author} {b.ISBN}".Contains(q,StringComparison.OrdinalIgnoreCase));
        return View(new LibrarianCatalogModel{Query=q??"",Books=books.ToList()});
    }

    [HttpGet,Authorize(Policy="LibraryPermission:catalog")] public IActionResult AddBook(){ViewBag.Menu="Catalog";return View(new BookInput{Copies=5});}
    [HttpPost,ValidateAntiForgeryToken,Authorize(Policy="LibraryPermission:catalog")]
    public IActionResult AddBook(BookInput input)
    {
        if(input.Year<1450||input.Year>DateTime.Today.Year+1||input.Copies<1||string.IsNullOrWhiteSpace(input.Title)||string.IsNullOrWhiteSpace(input.Author)||string.IsNullOrWhiteSpace(input.Category)){ModelState.AddModelError("","Kiểm tra lại nhan đề, tác giả, thể loại, năm và số lượng bản sao.");ViewBag.Menu="Catalog";return View(input);}
        if(!store.AddBook(input)){ModelState.AddModelError("","Không thể thêm tài liệu.");ViewBag.Menu="Catalog";return View(input);}
        store.Log(User.Identity!.Name!,"Thêm tài liệu: "+input.Title+" · "+input.Copies+" bản sao");TempData["Message"]=$"Đã thêm ‘{input.Title}’ và tạo {input.Copies} bản sao trong kho.";return RedirectToAction(nameof(Catalog));
    }

    [Authorize(Policy="LibraryPermission:readers")] public IActionResult Readers(string? q)
    {
        ViewBag.Menu="Readers";var readers=store.Accounts.Where(a=>a.Role==Roles.Reader);if(!string.IsNullOrWhiteSpace(q))readers=readers.Where(a=>$"{a.Name} {a.Code} {a.Username} {a.Email}".Contains(q,StringComparison.OrdinalIgnoreCase));return View(new LibrarianReadersModel{Query=q??"",Readers=readers.ToList(),LoanCounts=store.Loans.Where(l=>l.Returned is null).GroupBy(l=>l.Reader).ToDictionary(g=>g.Key,g=>g.Count())});
    }

    [HttpPost,ValidateAntiForgeryToken,Authorize(Policy="LibraryPermission:readers")]
    public IActionResult CreateReader(AccountInput input)
    {
        input.Role=Roles.Reader;if(!store.AddAccount(input)){TempData["Error"]="Không thể cấp thẻ. Kiểm tra tên đăng nhập duy nhất và mật khẩu (tối thiểu 8 ký tự, gồm chữ và số).";}else{store.Log(User.Identity!.Name!,"Cấp thẻ độc giả: "+input.Username);TempData["Message"]="Đã tạo hồ sơ và cấp thẻ thư viện cho độc giả.";}return RedirectToAction(nameof(Readers));
    }

    [Authorize(Policy="LibraryPermission:readers")] public IActionResult ReaderProfile(string id)
    {
        ViewBag.Menu="Readers";var reader=store.FindReader(id);if(reader is null)return NotFound();var loans=store.Loans.Where(x=>x.Reader==reader.Username).OrderByDescending(x=>x.Borrowed).ToList();return View(new LibrarianReaderProfileModel{Reader=reader,Books=store.Books.ToList(),Loans=loans.Where(x=>x.Returned is null).ToList(),History=loans.Where(x=>x.Returned is not null).ToList()});
    }

    [HttpPost,ValidateAntiForgeryToken,Authorize(Policy="LibraryPermission:readers")]
    public IActionResult SetReaderLock(string id,bool locked){var ok=store.SetReaderLocked(id,locked);if(ok)store.Log(User.Identity!.Name!,$"{(locked?"Khóa":"Mở khóa")} thẻ độc giả {id}");TempData[ok?"Message":"Error"]=ok?(locked?"Đã khóa thẻ độc giả.":"Đã mở khóa thẻ độc giả."):"Không tìm thấy độc giả.";return RedirectToAction(nameof(ReaderProfile),new{id});}
    [HttpPost,ValidateAntiForgeryToken,Authorize(Policy="LibraryPermission:readers")]
    public IActionResult ExtendCard(string id){var ok=store.ExtendReaderCard(id);if(ok)store.Log(User.Identity!.Name!,"Gia hạn thẻ độc giả "+id);TempData[ok?"Message":"Error"]=ok?"Đã gia hạn thẻ thêm 12 tháng.":"Không tìm thấy độc giả.";return RedirectToAction(nameof(ReaderProfile),new{id});}

    [HttpGet,Authorize(Policy="LibraryPermission:circulation")]
    public IActionResult Issue()
    {
        ViewBag.Menu="Issue";return View(new LibrarianIssuePageModel{Readers=store.Accounts.Where(a=>a.Role==Roles.Reader).ToList(),Books=store.Books.ToList(),Requests=store.Reservations.Where(r=>r.Status is "Chờ xử lý" or "Đang chờ tài liệu" or "Sẵn sàng nhận").OrderBy(r=>r.Requested).ToList()});
    }

    [HttpPost,ValidateAntiForgeryToken,Authorize(Policy="LibraryPermission:circulation")]
    public IActionResult Issue(ReaderIssueInput input)
    {
        var ok=store.IssueLoan(input.ReaderCode,input.BookId,out var barcode,out var message);TempData[ok?"Message":"Error"]=ok?$"{message} Mã bản sao: {barcode}.":message;if(ok)store.Log(User.Identity!.Name!,"Lập phiếu mượn "+barcode+" cho "+input.ReaderCode);return RedirectToAction(nameof(Issue));
    }

    [HttpPost,ValidateAntiForgeryToken,Authorize(Policy="LibraryPermission:circulation")]
    public IActionResult MarkReady(string id)
    {
        var ok=store.MarkReservationReady(id);TempData[ok?"Message":"Error"]=ok?"Đã giữ bản sao, độc giả có 3 ngày để đến nhận.":"Chưa có bản sẵn sàng, độc giả bị khóa hoặc đã đạt giới hạn mượn.";if(ok)store.Log(User.Identity!.Name!,"Chuyển yêu cầu "+id+" sang sẵn sàng nhận");return RedirectToAction(nameof(Issue));
    }

    [HttpPost,ValidateAntiForgeryToken,Authorize(Policy="LibraryPermission:circulation")]
    public IActionResult FulfillReservation(string id)
    {
        var ok=store.FulfillReservation(id);TempData[ok?"Message":"Error"]=ok?"Đã ghi nhận giao sách tại quầy.":"Không thể giao sách. Kiểm tra trạng thái yêu cầu và giới hạn mượn.";if(ok)store.Log(User.Identity!.Name!,"Giao sách theo yêu cầu "+id);return RedirectToAction(nameof(Issue));
    }

    [HttpGet,Authorize(Policy="LibraryPermission:circulation")]
    public IActionResult Returns()
    {
        ViewBag.Menu="Returns";return View(new LibrarianReturnPageModel{Loans=store.Loans.Where(x=>x.Returned is null).OrderBy(x=>x.Due).ToList(),Readers=store.Accounts.ToList(),Books=store.Books.ToList()});
    }

    [HttpPost,ValidateAntiForgeryToken,Authorize(Policy="LibraryPermission:circulation")]
    public IActionResult TakeReturn(string copyId)
    {
        var loan=store.Loans.FirstOrDefault(x=>x.CopyId==copyId&&x.Returned is null);if(loan is null){TempData["Error"]="Không tìm thấy bản sao đang được mượn.";return RedirectToAction(nameof(Returns));}if(loan.Due.Date<DateTime.Today&&!User.HasClaim("LibraryPermission","fines")){TempData["Error"]="Tài khoản chưa được cấp quyền xử lý phí phạt.";return RedirectToAction(nameof(Returns));}var ok=store.ReturnDetailed(copyId,out var fee);TempData[ok?"Message":"Error"]=ok?(fee>0?$"Đã nhận trả. Phí trễ hạn: {fee:N0} đ.":"Đã nhận trả tài liệu đúng hạn."):"Không tìm thấy bản sao đang được mượn.";if(ok)store.Log(User.Identity!.Name!,"Nhận trả "+copyId+(fee>0?$" · Phạt {fee:N0}đ":""));return RedirectToAction(nameof(Returns));
    }

    [HttpGet,Authorize(Policy="LibraryPermission:stock")]
    public IActionResult Stock()
    {
        ViewBag.Menu="Stock";return View(new LibrarianStockPageModel{Suppliers=store.Suppliers.ToList(),Books=store.Books.ToList(),Receipts=store.StockReceipts.ToList(),Liquidations=store.BookLiquidations.ToList(),Input=new StockReceiptInput{Lines=[new StockLineInput()]},LiquidationInput=new BookLiquidationInput{Lines=[new BookLiquidationLineInput()]}});
    }

    [HttpPost,ValidateAntiForgeryToken,Authorize(Policy="LibraryPermission:stock")]
    public IActionResult Stock(StockReceiptInput input)
    {
        var ok=store.ReceiveStock(input,User.Identity!.Name!,out var message);TempData[ok?"Message":"Error"]=message;if(ok)store.Log(User.Identity!.Name!,"Nhập kho theo phiếu nhà cung cấp "+input.SupplierId);return RedirectToAction(nameof(Stock));
    }

    [HttpPost,ValidateAntiForgeryToken,Authorize(Policy="LibraryPermission:stock")]
    public IActionResult Liquidate(BookLiquidationInput input)
    {
        var ok=store.LiquidateBooks(input,User.Identity!.Name!,out var message);TempData[ok?"Message":"Error"]=message;if(ok)store.Log(User.Identity!.Name!,"Thanh lý sách theo phiếu "+store.BookLiquidations.First().Id+" · "+input.Reason+" · "+message);return RedirectToAction(nameof(Stock));
    }
}
