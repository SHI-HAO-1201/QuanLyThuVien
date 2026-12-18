using System.Security.Claims;
using HDT_v2.Models;
using HDT_v2.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HDT_v2.Controllers;

[Authorize(Roles=Roles.Reader)]
public class ReaderController(LibraryStore store) : Controller
{
    [HttpGet]
    public IActionResult Explore(string? q,string? category,int? fromYear,int? toYear,bool availableOnly=false,string? language=null,string sort="relevance",int page=1)
    {
        var books=store.Books.AsEnumerable();
        if(!string.IsNullOrWhiteSpace(q))books=books.Where(b=>$"{b.Title} {b.Author} {b.Category} {b.Publisher}".Contains(q,StringComparison.OrdinalIgnoreCase));
        if(!string.IsNullOrWhiteSpace(category))books=books.Where(b=>b.Category==category);
        if(fromYear.HasValue)books=books.Where(b=>b.Year>=fromYear.Value);
        if(toYear.HasValue)books=books.Where(b=>b.Year<=toYear.Value);
        if(availableOnly)books=books.Where(b=>b.Available>0);
        if(!string.IsNullOrWhiteSpace(language))books=books.Where(b=>b.Language==language);
        books=sort=="newest"?books.OrderByDescending(b=>b.Year).ThenBy(b=>b.Title):books.OrderBy(b=>b.Title);
        var results=books.ToList();page=Math.Clamp(page,1,Math.Max(1,(int)Math.Ceiling(results.Count/6d)));
        ViewBag.Categories=new[]{"Công nghệ thông tin","Khoa học cơ bản","Kinh tế","Văn học"};
        SetReaderChrome();
        return View(new ReaderCatalogModel{Books=results.Skip((page-1)*6).Take(6).ToList(),Total=results.Count,Query=q,Category=category,FromYear=fromYear,ToYear=toYear,AvailableOnly=availableOnly,Language=language??"",Sort=sort,Page=page});
    }

    [HttpGet]
    public IActionResult Details(string id)
    {
        SetReaderChrome();
        var book=store.Books.FirstOrDefault(x=>x.Id==id);if(book is null)return NotFound();
        var active=store.Loans.Where(x=>x.BookId==id&&x.Returned==null).ToList();
        var copies=new List<CopyStatus>();
        for(var i=1;i<=Math.Min(book.Copies,12);i++){var loan=active.ElementAtOrDefault(i-1);var barcode=loan?.CopyId??("BS"+int.Parse(id[2..]).ToString("D4")+i.ToString("D2"));var status=loan is not null?"Đang mượn":i<=active.Count+book.Available?"Sẵn sàng":"Đặt chỗ";copies.Add(new(barcode,"Tầng 2 · Kệ "+book.Shelf,status,loan?.Due));}
        var user=User.Identity!.Name!;
        var alreadyReserved=store.Reservations.Any(x=>x.Reader==user&&x.BookId==id&&x.Status is "Chờ xử lý" or "Đang chờ tài liệu" or "Sẵn sàng nhận");
        return View(new ReaderDetailModel{Book=book,Copies=copies,CanReserve=!alreadyReserved&&!store.Loans.Any(x=>x.Reader==user&&x.BookId==id&&x.Returned==null),AlreadyReserved=alreadyReserved,IsSaved=store.GetSavedBooks(user).Any(x=>x.Book.Id==id)});
    }

    [HttpGet]
    public IActionResult MyLibrary(string tab="loans")
    {
        SetReaderChrome();var user=User.Identity!.Name!;var loans=store.Loans.Where(x=>x.Reader==user).OrderByDescending(x=>x.Borrowed).Select(x=>new ReaderLoan(store.Books.FirstOrDefault(b=>b.Id==x.BookId)?.Title??x.BookId,x.CopyId,x.Borrowed,x.Due,x.Renewals,store.Reservations.Any(r=>r.BookId==x.BookId&&r.Status is "Chờ xử lý" or "Đang chờ tài liệu" or "Sẵn sàng nhận"),x.Returned)).ToList();
        var reserves=store.Reservations.Where(x=>x.Reader==user&&x.Status is not "Đã hủy" and not "Đã nhận" and not "Hết hạn").OrderByDescending(x=>x.Requested).Select(x=>new ReservationView(x.Id,store.Books.FirstOrDefault(b=>b.Id==x.BookId)?.Title??x.BookId,x.Requested,x.Status,x.ExpiresAt)).ToList();
        return View(new ReaderLibraryModel{Account=CurrentReader(),Loans=loans,Reservations=reserves,Tab=tab});
    }

    [HttpGet]
    public IActionResult Profile(){SetReaderChrome();return View(new ReaderProfileInput{Email=CurrentReader().Email,Phone=CurrentReader().Phone});}

    [HttpPost,ValidateAntiForgeryToken]
    public IActionResult Profile(ReaderProfileInput input)
    {
        SetReaderChrome();
        var ok=store.UpdateReaderProfile(User.Identity!.Name!,input,out var message);TempData[ok?"Success":"Error"]=message;
        if(ok)store.Log(User.Identity.Name!,"Cập nhật hồ sơ cá nhân");
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost,ValidateAntiForgeryToken]
    public IActionResult Reserve(string bookId)
    {
        var ok=store.AddReservation(User.Identity!.Name!,bookId);TempData[ok?"Success":"Error"]=ok?"Đã thêm yêu cầu vào danh sách lưu. Thư viện sẽ xử lý và thông báo khi tài liệu sẵn sàng.":"Bạn đã có yêu cầu hoặc đang mượn tài liệu này rồi.";TempData["OpenSavedModal"]=ok;
        if(ok)store.Log(User.Identity.Name!,"Đặt trước tài liệu "+bookId);
        return RedirectToAction(nameof(Details),new{id=bookId});
    }

    [HttpPost,ValidateAntiForgeryToken]
    public IActionResult SaveBook(string bookId,string? returnUrl)
    {
        var ok=store.SaveBook(User.Identity!.Name!,bookId);TempData[ok?"Success":"Error"]=ok?"Đã lưu tài liệu.":"Tài liệu đã nằm trong danh sách đã lưu.";TempData["OpenSavedModal"]=true;
        if(ok)store.Log(User.Identity!.Name!,"Lưu tài liệu "+bookId);
        return Url.IsLocalUrl(returnUrl)?LocalRedirect(returnUrl):RedirectToAction(nameof(Explore))!;
    }

    [HttpPost,ValidateAntiForgeryToken]
    public IActionResult RemoveSavedBook(string bookId,string? returnUrl)
    {
        store.RemoveSavedBook(User.Identity!.Name!,bookId);TempData["OpenSavedModal"]=true;
        return Url.IsLocalUrl(returnUrl)?LocalRedirect(returnUrl):RedirectToAction(nameof(Explore))!;
    }

    [HttpPost,ValidateAntiForgeryToken]
    public IActionResult CancelReservation(string id)
    {
        var ok=store.CancelReservation(User.Identity!.Name!,id);TempData[ok?"Success":"Error"]=ok?"Đã hủy yêu cầu đặt trước.":"Không thể hủy yêu cầu này.";
        if(ok)store.Log(User.Identity.Name!,"Hủy đặt trước "+id);
        return RedirectToAction(nameof(MyLibrary),new{tab="reservations"});
    }

    [HttpPost,ValidateAntiForgeryToken]
    public IActionResult Renew(string copyId)
    {
        var username=User.Identity?.Name;if(string.IsNullOrEmpty(username))return Challenge();
        var loan=store.Loans.FirstOrDefault(x=>x.Reader==username&&x.CopyId==copyId);
        var ok=loan is not null&&store.CanRenew(loan)&&store.Renew(username,copyId);
        TempData[ok?"Success":"Error"]=ok?"Đã gia hạn tài liệu thêm 7 ngày.":"Không thể gia hạn: quá hạn, hết lượt hoặc có người đang đặt tài liệu.";
        if(ok)store.Log(username,"Gia hạn bản sao "+copyId);
        return RedirectToAction(nameof(MyLibrary));
    }

    private Account CurrentReader()=>store.FindAccount(User.Identity!.Name!)!;
    private void SetReaderChrome(){var username=User.Identity!.Name!;var saved=store.GetSavedBooks(username);ViewBag.Account=CurrentReader();ViewBag.SavedBooks=saved;ViewBag.SavedBookIds=saved.Select(x=>x.Book.Id).ToHashSet();}
}
