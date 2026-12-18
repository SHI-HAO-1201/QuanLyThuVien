using System.Globalization;
using System.Text;
using HDT_v2.Models;
using HDT_v2.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HDT_v2.Controllers;

[Authorize(Roles = Roles.Admin)]
public class AdminController(LibraryStore store, IWebHostEnvironment environment) : Controller
{
    private string BackupFolder => Path.Combine(environment.ContentRootPath, "App_Data", "backups");
    private static readonly string[] PermissionNames = ["Quản lý tài liệu", "Quản lý độc giả & thẻ", "Mượn – trả", "Xử lý phí phạt", "Kho & nhà cung cấp", "Báo cáo thống kê", "Quản lý tài khoản", "Sao lưu & khôi phục", "Nhật ký hệ thống"];

    public IActionResult Index()
    {
        if(User.HasClaim("LibraryPermission","reports"))return RedirectToAction(nameof(Reports));
        if(User.HasClaim("LibraryPermission","accounts"))return RedirectToAction(nameof(Accounts));
        if(User.HasClaim("LibraryPermission","backups")||User.HasClaim("LibraryPermission","logs"))return RedirectToAction(nameof(Data));
        if(User.HasClaim("LibraryPermission","catalog"))return RedirectToAction("Catalog","Librarian");
        if(User.HasClaim("LibraryPermission","readers"))return RedirectToAction("Readers","Librarian");
        if(User.HasClaim("LibraryPermission","circulation"))return RedirectToAction("Issue","Librarian");
        if(User.HasClaim("LibraryPermission","stock"))return RedirectToAction("Stock","Librarian");
        return Forbid();
    }

    [Authorize(Policy="LibraryPermission:reports")]
    public IActionResult Reports(DateTime? from, DateTime? to)
    {
        ViewBag.Menu = "Reports";
        var end = to?.Date ?? DateTime.Today;
        var start = from?.Date ?? new DateTime(end.Year, end.Month, 1);
        if (start > end) (start, end) = (end, start);
        var books = store.Books.ToDictionary(b => b.Id);
        var loans = store.Loans.Where(l => l.Borrowed.Date >= start && l.Borrowed.Date <= end).ToList();
        var returned = loans.Where(l => l.Returned.HasValue && l.Returned.Value.Date <= end).ToList();
        var sixMonthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5);
        var model = new AdminReportModel
        {
            From = start, To = end, BorrowCount = loans.Count, ReturnCount = returned.Count,
            ActiveReaders = loans.Select(l => l.Reader).Distinct(StringComparer.OrdinalIgnoreCase).Count(),
            OnTimePercent = returned.Count == 0 ? 100 : Math.Round(returned.Count(l => l.Returned!.Value.Date <= l.Due.Date) * 100d / returned.Count, 1),
            CirculatingCopies = store.Loans.Count(l => l.Returned is null),
            LiquidationRevenue = store.BookLiquidations.Where(x => x.LiquidatedAt.Date >= start && x.LiquidatedAt.Date <= end).Sum(x => x.Revenue),
            LiquidatedCopies = store.BookLiquidations.Where(x => x.LiquidatedAt.Date >= start && x.LiquidatedAt.Date <= end).Sum(x => x.Lines.Sum(line => line.Quantity)),
            Categories = loans.Where(l => books.ContainsKey(l.BookId)).GroupBy(l => books[l.BookId].Category).Select(g => (g.Key, g.Count())).OrderByDescending(x => x.Item2).Take(5).ToList(),
            TopBooks = loans.Where(l => books.ContainsKey(l.BookId)).GroupBy(l => l.BookId).Select(g => (books[g.Key], g.Count())).OrderByDescending(x => x.Item2).Take(5).ToList(),
            MonthlyActivity = Enumerable.Range(0, 6).Select(offset => { var month=sixMonthStart.AddMonths(offset);var monthLoans=store.Loans;return (month.ToString("MM"),monthLoans.Count(l=>l.Borrowed.Year==month.Year&&l.Borrowed.Month==month.Month),monthLoans.Count(l=>l.Returned.HasValue&&l.Returned.Value.Year==month.Year&&l.Returned.Value.Month==month.Month)); }).ToList()
        };
        return View(model);
    }

    [Authorize(Policy="LibraryPermission:reports")]
    public IActionResult ExportReport(DateTime? from, DateTime? to)
    {
        var end = to?.Date ?? DateTime.Today; var start = from?.Date ?? new DateTime(end.Year, end.Month, 1);
        var rows = store.Loans.Where(l => l.Borrowed.Date >= start && l.Borrowed.Date <= end).ToList();
        var books = store.Books.ToDictionary(b => b.Id); var users = store.Accounts.ToDictionary(a => a.Username, StringComparer.OrdinalIgnoreCase);
        static string Csv(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
        var csv = new StringBuilder("Mã phiếu,Tài liệu,Độc giả,Ngày mượn,Hạn trả,Ngày trả\r\n");
        foreach (var loan in rows) csv.AppendJoin(',', Csv(loan.CopyId), Csv(books.GetValueOrDefault(loan.BookId)?.Title ?? loan.BookId), Csv(users.GetValueOrDefault(loan.Reader)?.Name ?? loan.Reader), Csv(loan.Borrowed.ToString("dd/MM/yyyy")), Csv(loan.Due.ToString("dd/MM/yyyy")), Csv(loan.Returned?.ToString("dd/MM/yyyy") ?? "Đang mượn")).Append("\r\n");
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray(), "text/csv; charset=utf-8", $"bao-cao-thu-vien-{start:yyyyMMdd}-{end:yyyyMMdd}.csv");
    }

    [Authorize(Policy="LibraryPermission:accounts")]
    public IActionResult Accounts(string? q, string? role)
    {
        ViewBag.Menu = "Accounts";
        var accounts = store.Accounts.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(q)) accounts = accounts.Where(a => $"{a.Username} {a.Name} {a.Email} {a.Code}".Contains(q, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(role)) accounts = accounts.Where(a => a.Role == role);
        var all = store.Accounts;
        return View(new AdminAccountsModel { Query = q ?? "", Role = role, Accounts = accounts.OrderBy(a => a.Role).ThenBy(a => a.Name).ToList(), TotalAccounts = all.Count, AdminCount = all.Count(a => a.Role == Roles.Admin), LibrarianCount = all.Count(a => a.Role == Roles.Librarian), ReaderCount = all.Count(a => a.Role == Roles.Reader) });
    }

    [HttpGet,Authorize(Policy="LibraryPermission:accounts")] public IActionResult CreateAccount() { ViewBag.Menu = "Accounts"; ViewBag.PermissionNames = PermissionNames; return View(new AccountInput { Role = Roles.Librarian, Permissions = LibraryPermissions.ForRole(Roles.Librarian) }); }

    [HttpPost, ValidateAntiForgeryToken,Authorize(Policy="LibraryPermission:accounts")]
    public IActionResult CreateAccount(AccountInput input)
    {
        ViewBag.Menu = "Accounts"; ViewBag.PermissionNames = PermissionNames;
        if (input.Password != input.ConfirmPassword) ModelState.AddModelError(nameof(input.ConfirmPassword), "Mật khẩu nhập lại chưa khớp.");
        if (string.IsNullOrWhiteSpace(input.Email) || !input.Email.Contains('@')) ModelState.AddModelError(nameof(input.Email), "Vui lòng nhập email hợp lệ.");
        if (!ModelState.IsValid || !store.AddAccount(input))
        {
            if (ModelState.IsValid) ModelState.AddModelError("", "Không thể tạo tài khoản. Tên đăng nhập có thể đã tồn tại hoặc mật khẩu chưa đủ mạnh.");
            return View(input);
        }
        store.Log(User.Identity!.Name!, $"Tạo tài khoản {input.Username} · {input.Role} · quyền: {string.Join(',', input.Permissions)}");
        TempData["Message"] = $"Đã tạo tài khoản {input.Username} và ghi nhật ký.";
        return RedirectToAction(nameof(Accounts));
    }

    [HttpPost, ValidateAntiForgeryToken,Authorize(Policy="LibraryPermission:accounts")]
    public IActionResult UpdatePermissions(string username, string role, string[]? permissions)
    {
        var ok = store.UpdateAccountPermissions(username, role, permissions ?? []);
        TempData[ok ? "Message" : "Error"] = ok ? "Đã cập nhật vai trò và quyền truy cập." : "Không thể cập nhật. Hãy đảm bảo hệ thống còn ít nhất một quản trị viên.";
        if (ok) store.Log(User.Identity!.Name!, $"Cập nhật phân quyền {username} → {role}");
        return RedirectToAction(nameof(Accounts));
    }

    [HttpPost, ValidateAntiForgeryToken,Authorize(Policy="LibraryPermission:accounts")]
    public IActionResult ToggleAccount(string username)
    {
        var account = store.FindAccount(username);
        if (account is null) { TempData["Error"] = "Không tìm thấy tài khoản."; return RedirectToAction(nameof(Accounts)); }
        var locked = !account.Locked;
        var ok = username != User.Identity!.Name && store.SetAccountLocked(username, locked);
        TempData[ok ? "Message" : "Error"] = ok ? (locked ? "Đã khóa tài khoản." : "Đã mở khóa tài khoản.") : "Không thể khóa chính mình hoặc quản trị viên cuối cùng.";
        if (ok) store.Log(User.Identity!.Name!, $"{(locked ? "Khóa" : "Mở khóa")} tài khoản {username}");
        return RedirectToAction(nameof(Accounts));
    }

    [HttpPost, ValidateAntiForgeryToken,Authorize(Policy="LibraryPermission:accounts")]
    public IActionResult ResetPassword(string username)
    {
        if (!store.ResetAccountPassword(username, out var temporaryPassword)) { TempData["Error"] = "Không tìm thấy tài khoản."; return RedirectToAction(nameof(Accounts)); }
        store.Log(User.Identity!.Name!, "Đặt lại mật khẩu " + username);
        TempData["Message"] = $"Mật khẩu tạm cho {username}: {temporaryPassword} · Hãy gửi riêng cho người dùng và yêu cầu đổi sau khi đăng nhập.";
        return RedirectToAction(nameof(Accounts));
    }

    public IActionResult Data()
    {
        var canBackup=User.HasClaim("LibraryPermission","backups");var canViewLogs=User.HasClaim("LibraryPermission","logs");if(!canBackup&&!canViewLogs)return Forbid();
        ViewBag.Menu = "Data"; Directory.CreateDirectory(BackupFolder);
        var backups = canBackup?Directory.EnumerateFiles(BackupFolder, "*.json").Select(path => new FileInfo(path)).OrderByDescending(f => f.CreationTimeUtc).Select(f => new AdminBackup(f.Name, f.CreationTime, f.Length)).ToList():[];
        var now=DateTime.Now;var next=new DateTime(now.Year,now.Month,now.Day,2,0,0);if(next<=now)next=next.AddDays(1);
        return View(new AdminDataModel { Backups = backups, Logs = canViewLogs?store.Logs.ToList():[], NextAutomaticBackup=next,CanBackup=canBackup,CanViewLogs=canViewLogs });
    }

    [HttpPost, ValidateAntiForgeryToken,Authorize(Policy="LibraryPermission:backups")]
    public IActionResult BackupNow()
    {
        Directory.CreateDirectory(BackupFolder); var file = $"SGU-{DateTime.Now:yyyyMMdd-HHmmss}.json";
        System.IO.File.WriteAllBytes(Path.Combine(BackupFolder, file), store.ExportSnapshot());
        store.Log(User.Identity!.Name!, "Tạo bản sao lưu " + file); TempData["Message"] = "Đã sao lưu dữ liệu thư viện.";
        return RedirectToAction(nameof(Data));
    }

    [Authorize(Policy="LibraryPermission:backups")]
    public IActionResult DownloadBackup(string file)
    {
        if (string.IsNullOrWhiteSpace(file) || Path.GetFileName(file) != file) return BadRequest();
        var path = Path.Combine(BackupFolder, file); return System.IO.File.Exists(path) ? PhysicalFile(path, "application/json", file) : NotFound();
    }

    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(30_000_000),Authorize(Policy="LibraryPermission:backups")]
    public async Task<IActionResult> RestoreBackup(IFormFile? backup)
    {
        if (backup is null || backup.Length is 0 or > 30_000_000) { TempData["Error"] = "Chọn tệp sao lưu JSON hợp lệ (tối đa 30 MB)."; return RedirectToAction(nameof(Data)); }
        await using var input = backup.OpenReadStream(); using var memory = new MemoryStream(); await input.CopyToAsync(memory);
        if (!store.RestoreSnapshot(memory.ToArray())) { TempData["Error"] = "Tệp không phải bản sao lưu thư viện hợp lệ."; return RedirectToAction(nameof(Data)); }
        store.Log(User.Identity!.Name!, "Khôi phục dữ liệu từ " + Path.GetFileName(backup.FileName)); TempData["Message"] = "Đã khôi phục dữ liệu từ bản sao lưu.";
        return RedirectToAction(nameof(Data));
    }
}
