namespace HDT_v2.Models;

public static class Roles
{
    public const string Admin = "Quản trị viên", Librarian = "Thủ thư", Reader = "Độc giả";
}
public record Account(string Username, string Name, string Role, string Password, string Email, string Code, bool Locked = false, string Phone = "", DateTime? CardExpiresAt = null, decimal FineBalance = 0, string[]? Permissions = null);
public record Book(string Id, string Title, string Author, string Category, int Year, string Publisher, string Shelf, int Copies, int Available)
{
    public string ISBN { get; init; } = "";
    public string Language { get; init; } = "Tiếng Việt";
    public string Classification { get; init; } = "005.73 · Khoa học máy tính";
    public string Description { get; init; } = "Tài liệu phục vụ học tập, nghiên cứu và thực hành tại bậc đại học.";
}
public record Loan(string Reader, string BookId, string CopyId, DateTime Borrowed, DateTime Due, DateTime? Returned = null, int Renewals = 0);
public record Reservation(string Id, string Reader, string BookId, DateTime Requested, string Status = "Chờ xử lý", DateTime? ReadyAt = null, DateTime? ExpiresAt = null, string? CopyBarcode = null);
public record LogEntry(DateTime At, string Actor, string Action);
public class LoginInput { public string Username { get; set; } = ""; public string Password { get; set; } = ""; }
public class BookInput { public string Title { get; set; } = ""; public string Author { get; set; } = ""; public string Category { get; set; } = ""; public string Publisher { get; set; } = "Thư viện SGU"; public string ISBN { get; set; } = ""; public string Language { get; set; } = "Tiếng Việt"; public string Description { get; set; } = ""; public int Year { get; set; } = 2026; public int Copies { get; set; } = 1; public string Shelf { get; set; } = "A1-01"; }
public class AccountInput { public string Name { get; set; } = ""; public string Username { get; set; } = ""; public string Email { get; set; } = ""; public string Phone { get; set; } = ""; public string Role { get; set; } = Roles.Reader; public string Password { get; set; } = ""; public string ConfirmPassword { get; set; } = ""; public string[] Permissions { get; set; } = []; }
public class WorkspaceModel
{
    public string Section { get; set; } = "overview"; public string Query { get; set; } = "";
    public string UserName { get; set; } = ""; public string UserRole { get; set; } = "";
    public List<Book> Books { get; set; } = []; public List<Account> Accounts { get; set; } = []; public List<Loan> Loans { get; set; } = []; public List<Reservation> Reservations { get; set; } = []; public List<LogEntry> Logs { get; set; } = [];
    public int TotalTitles => Books.Count; public int Available => Books.Sum(b => b.Available); public int ActiveLoans => Loans.Count(l => l.Returned == null);
}
public class ReaderCatalogModel
{
    public List<Book> Books { get; set; } = []; public string? Query { get; set; } public string? Category { get; set; } public int? FromYear { get; set; } public int? ToYear { get; set; } public bool AvailableOnly { get; set; } public string Language { get; set; } = ""; public string Sort { get; set; } = "relevance"; public int Page { get; set; } = 1; public int Total { get; set; }
    public int Pages => Math.Max(1,(int)Math.Ceiling(Total/6d));
}
public class ReaderDetailModel { public Book Book { get; set; } = null!; public List<CopyStatus> Copies { get; set; } = []; public bool CanReserve { get; set; } public bool AlreadyReserved { get; set; } public bool IsSaved { get; set; } }
public record CopyStatus(string Barcode,string Shelf,string Status,DateTime? Due);
public class ReaderLibraryModel { public Account Account { get; set; } = null!; public List<ReaderLoan> Loans { get; set; } = []; public List<ReservationView> Reservations { get; set; } = []; public string Tab { get; set; } = "loans"; public string CardExpiry { get; set; } = "15/11/2027"; public decimal FineBalance { get; set; } }
public record ReaderLoan(string BookTitle,string CopyId,DateTime Borrowed,DateTime Due,int Renewals,bool HasReservation,DateTime? Returned);
public record ReservationView(string Id,string BookTitle,DateTime Requested,string Status,DateTime? ExpiresAt);
public record SavedBookItem(Book Book,string Status,int Quantity=1);

public record Supplier(string Id,string Name,string Address,string Phone,bool Active=true);
public record StockReceipt(string Id,string SupplierId,string Librarian,DateTime ReceivedAt,List<StockReceiptLine> Lines,decimal Total);
public record StockReceiptLine(string BookId,int Quantity,decimal UnitPrice);
public class StockReceiptInput { public string SupplierId { get; set; } = ""; public List<StockLineInput> Lines { get; set; } = []; }
public class StockLineInput { public string BookId { get; set; } = ""; public int Quantity { get; set; } public decimal UnitPrice { get; set; } }
public record BookLiquidation(string Id,string SupplierId,string Librarian,DateTime LiquidatedAt,string Reason,List<BookLiquidationLine> Lines,decimal Revenue);
public record BookLiquidationLine(string BookId,int Quantity,decimal UnitPrice);
public class BookLiquidationInput { public string SupplierId { get; set; } = ""; public string Reason { get; set; } = ""; public List<BookLiquidationLineInput> Lines { get; set; } = []; }
public class BookLiquidationLineInput { public string BookId { get; set; } = ""; public int Quantity { get; set; } public decimal UnitPrice { get; set; } }
public class ReaderIssueInput { public string ReaderCode { get; set; } = ""; public string BookId { get; set; } = ""; }
public class LibrarianDashboardModel { public int Titles { get; set; } public int Readers { get; set; } public int ActiveLoans { get; set; } public int Overdue { get; set; } public List<LogEntry> RecentActivity { get; set; } = []; public List<Reservation> Requests { get; set; } = []; public List<Account> Accounts { get; set; } = []; public List<Book> Books { get; set; } = []; }
public class LibrarianCatalogModel { public string Query { get; set; } = ""; public List<Book> Books { get; set; } = []; }
public class LibrarianReaderProfileModel { public Account Reader { get; set; } = null!; public List<Book> Books { get; set; } = []; public List<Loan> Loans { get; set; } = []; public List<Loan> History { get; set; } = []; }
public class LibrarianReadersModel { public string Query { get; set; } = ""; public List<Account> Readers { get; set; } = []; public Dictionary<string,int> LoanCounts { get; set; } = []; }
public class LibrarianIssuePageModel { public ReaderIssueInput Input { get; set; } = new(); public List<Account> Readers { get; set; } = []; public List<Book> Books { get; set; } = []; public List<Reservation> Requests { get; set; } = []; }
public class LibrarianReturnPageModel { public List<Loan> Loans { get; set; } = []; public List<Account> Readers { get; set; } = []; public List<Book> Books { get; set; } = []; }
public class LibrarianStockPageModel { public List<Supplier> Suppliers { get; set; } = []; public List<Book> Books { get; set; } = []; public List<StockReceipt> Receipts { get; set; } = []; public List<BookLiquidation> Liquidations { get; set; } = []; public BookLiquidationInput LiquidationInput { get; set; } = new(); public StockReceiptInput Input { get; set; } = new(); }
public class ReaderProfileInput { public string Email { get; set; } = ""; public string Phone { get; set; } = ""; public string CurrentPassword { get; set; } = ""; public string NewPassword { get; set; } = ""; public string ConfirmPassword { get; set; } = ""; }

public static class LibraryPermissions
{
    public static readonly string[] All = ["catalog", "readers", "circulation", "fines", "stock", "reports", "accounts", "backups", "logs"];
    public static string[] ForRole(string role) => role == Roles.Admin ? All.ToArray() : role == Roles.Librarian ? ["catalog", "readers", "circulation", "fines", "stock", "reports"] : [];
    public static string[] Effective(Account account) => account.Permissions ?? ForRole(account.Role);
}

public class AdminReportModel
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public int BorrowCount { get; set; }
    public int ReturnCount { get; set; }
    public int ActiveReaders { get; set; }
    public double OnTimePercent { get; set; }
    public int CirculatingCopies { get; set; }
    public decimal LiquidationRevenue { get; set; }
    public int LiquidatedCopies { get; set; }
    public List<(string Name, int Count)> Categories { get; set; } = [];
    public List<(Book Book, int Count)> TopBooks { get; set; } = [];
    public List<(string Month, int Borrow, int Return)> MonthlyActivity { get; set; } = [];
}

public class AdminAccountsModel
{
    public string Query { get; set; } = "";
    public string? Role { get; set; }
    public List<Account> Accounts { get; set; } = [];
    public int TotalAccounts { get; set; }
    public int AdminCount { get; set; }
    public int LibrarianCount { get; set; }
    public int ReaderCount { get; set; }
    public string[] PermissionKeys { get; set; } = LibraryPermissions.All;
}

public record AdminBackup(string FileName, DateTime CreatedAt, long Bytes);
public class AdminDataModel
{
    public List<AdminBackup> Backups { get; set; } = [];
    public List<LogEntry> Logs { get; set; } = [];
    public DateTime NextAutomaticBackup { get; set; }
    public bool CanBackup { get; set; }
    public bool CanViewLogs { get; set; }
}
