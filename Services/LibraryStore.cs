using HDT_v2.Models;
using Microsoft.AspNetCore.Identity;
using System.Text.Json;

namespace HDT_v2.Services;

public class LibraryStore
{
    private readonly object _gate = new();
    private readonly string _dataFile;
    private static readonly PasswordHasher<Account> Hasher = new();
    private readonly List<Account> _accounts = [];
    private readonly List<Book> _books = [
        new("TL0001", "Cấu trúc dữ liệu và giải thuật", "Nguyễn Đức Nghĩa", "Công nghệ thông tin", 2023, "ĐHQG Hà Nội", "A1-02", 12, 8),
        new("TL0002", "Cơ sở dữ liệu", "Nguyễn Thị Ngọc Mai", "Công nghệ thông tin", 2022, "ĐHQG TP.HCM", "A1-03", 8, 5),
        new("TL0003", "Mạng máy tính", "Nguyễn Thúc Hải", "Công nghệ thông tin", 2021, "Giáo dục", "A2-01", 9, 6),
        new("TL0004", "Xác suất và thống kê", "Lê Văn Tiến", "Khoa học cơ bản", 2024, "Giáo dục", "B1-04", 10, 7),
        new("TL0005", "Kinh tế học đại cương", "Phạm Minh Tuấn", "Kinh tế", 2023, "Lao động", "C1-02", 6, 4),
        new("TL0006", "Lập trình hướng đối tượng", "Trần Văn Lăng", "Công nghệ thông tin", 2024, "ĐHQG TP.HCM", "A2-02", 10, 9),
        .. _seedEnglishBooks];
    private readonly List<Loan> _loans = [];
    private readonly List<LogEntry> _logs = [];
    private readonly List<Reservation> _reservations = [];
    private readonly List<SavedBookLink> _savedBooks = [];
    private readonly List<Supplier> _suppliers = [new("NCC0001","NXB Giáo dục Việt Nam","81 Trần Hưng Đạo, Hà Nội","024 3822 0001"),new("NCC0002","Nhà xuất bản Đại học Quốc gia TP.HCM","Linh Trung, Thủ Đức, TP.HCM","028 3724 2181")];
    private readonly List<StockReceipt> _stockReceipts = [];
    private readonly List<BookLiquidation> _bookLiquidations = [];
    public LibraryStore(IWebHostEnvironment environment, IConfiguration configuration)
    {
        _accounts.AddRange(CreateDemoAccounts(configuration));
        _loans.AddRange(CreateDemoLoans(_accounts));
        _dataFile=Path.Combine(environment.ContentRootPath,"App_Data","library.json");
        if(!File.Exists(_dataFile)) return;
        try
        {
            var data=JsonSerializer.Deserialize<LibraryData>(File.ReadAllText(_dataFile));
            if(data is null)return;
            _accounts.Clear();_accounts.AddRange(data.Accounts);
            _books.Clear();_books.AddRange(data.Books);
            _loans.Clear();_loans.AddRange(data.Loans);
            _logs.Clear();_logs.AddRange(data.Logs);
            _reservations.Clear();if(data.Reservations is not null)_reservations.AddRange(data.Reservations);
            _savedBooks.Clear();if(data.SavedBooks is not null)_savedBooks.AddRange(data.SavedBooks);
            _suppliers.Clear();_suppliers.AddRange(data.Suppliers is {Count:>0}?data.Suppliers:[new("NCC0001","NXB Giáo dục Việt Nam","81 Trần Hưng Đạo, Hà Nội","024 3822 0001"),new("NCC0002","Nhà xuất bản Đại học Quốc gia TP.HCM","Linh Trung, Thủ Đức, TP.HCM","028 3724 2181")]);
            _stockReceipts.Clear();if(data.StockReceipts is not null)_stockReceipts.AddRange(data.StockReceipts);
            _bookLiquidations.Clear();if(data.BookLiquidations is not null)_bookLiquidations.AddRange(data.BookLiquidations);
            AddMissingEnglishSamples();
        }
        catch(JsonException) { /* Keep the built-in demo data if a manual edit corrupts the store file. */ }
    }
    private void AddMissingEnglishSamples()
    {
        var missing = new[] { "TL9001", "TL9002", "TL9003", "TL9004", "TL9005", "TL9006" }
            .Where(id => !_books.Any(book => book.Id == id))
            .Select(id => _seedEnglishBooks.First(book => book.Id == id))
            .ToList();
        if (missing.Count == 0) return;
        _books.AddRange(missing);
        SaveLocked();
    }

    private static readonly Book[] _seedEnglishBooks =
    [
        new("TL9001", "Clean Code: A Handbook of Agile Software Craftsmanship", "Robert C. Martin", "Công nghệ thông tin", 2008, "Prentice Hall", "E1-01", 4, 4) { Language = "Tiếng Anh", Description = "A practical guide to writing readable, maintainable software and building professional programming habits." },
        new("TL9002", "The Pragmatic Programmer", "David Thomas & Andrew Hunt", "Công nghệ thông tin", 2019, "Addison-Wesley", "E1-02", 4, 4) { Language = "Tiếng Anh", Description = "Timeless techniques and practical advice for improving the craft of software development." },
        new("TL9003", "Introduction to Algorithms", "Thomas H. Cormen et al.", "Công nghệ thông tin", 2022, "MIT Press", "E1-03", 3, 3) { Language = "Tiếng Anh", Description = "A comprehensive textbook covering core algorithms, data structures, and their analysis." },
        new("TL9004", "Computer Networking: A Top-Down Approach", "James F. Kurose & Keith W. Ross", "Công nghệ thông tin", 2021, "Pearson", "E1-04", 3, 3) { Language = "Tiếng Anh", Description = "An application-focused introduction to computer networking concepts and Internet protocols." },
        new("TL9005", "Database System Concepts", "Abraham Silberschatz et al.", "Công nghệ thông tin", 2019, "McGraw-Hill", "E1-05", 3, 3) { Language = "Tiếng Anh", Description = "A foundational introduction to database design, relational models, SQL, and transaction processing." },
        new("TL9006", "Operating System Concepts", "Abraham Silberschatz et al.", "Công nghệ thông tin", 2018, "Wiley", "E1-06", 3, 3) { Language = "Tiếng Anh", Description = "A clear overview of operating-system principles, processes, memory, storage, and security." }
    ];
    private void SaveLocked()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_dataFile)!);
        var data=new LibraryData(_accounts,_books,_loans,_logs,_reservations,_savedBooks,_suppliers,_stockReceipts,_bookLiquidations);
        var temp=_dataFile+".tmp";
        File.WriteAllText(temp,JsonSerializer.Serialize(data,new JsonSerializerOptions{WriteIndented=true}));
        File.Move(temp,_dataFile,true);
    }
    private static List<Account> CreateDemoAccounts(IConfiguration configuration)
    {
        var accounts = new List<Account>();
        AddDemoAccount(accounts, configuration, "DemoAccounts:AdminPassword", "admin.sgu", "Demo Administrator", Roles.Admin, "admin@example.com", "AD001");
        AddDemoAccount(accounts, configuration, "DemoAccounts:LibrarianPassword", "thuthu", "Demo Librarian", Roles.Librarian, "librarian@example.com", "TT001");
        AddDemoAccount(accounts, configuration, "DemoAccounts:ReaderPassword", "hoangnam.dg", "Demo Reader 1", Roles.Reader, "reader1@example.com", "DG00241");
        AddDemoAccount(accounts, configuration, "DemoAccounts:ReaderPassword", "minhkhang.dg", "Demo Reader 2", Roles.Reader, "reader2@example.com", "DG00242");
        return accounts;
    }

    private static void AddDemoAccount(List<Account> accounts, IConfiguration configuration, string passwordKey, string username, string name, string role, string email, string code)
    {
        var password = configuration[passwordKey];
        if (string.IsNullOrWhiteSpace(password)) return;
        if (password.Length < 12)
            throw new InvalidOperationException($"Configuration '{passwordKey}' must contain at least 12 characters.");

        var account = new Account(username, name, role, "", email, code, Phone: string.Empty);
        accounts.Add(account with { Password = Hasher.HashPassword(account, password) });
    }

    private static List<Loan> CreateDemoLoans(List<Account> accounts)
    {
        var loans = new List<Loan>();
        if (accounts.Any(account => account.Username == "hoangnam.dg"))
        {
            loans.Add(new("hoangnam.dg", "TL0002", "BS000020", DateTime.Today.AddDays(-6), DateTime.Today.AddDays(8)));
            loans.Add(new("hoangnam.dg", "TL0004", "BS000041", DateTime.Today.AddDays(-20), DateTime.Today.AddDays(-2)));
        }
        if (accounts.Any(account => account.Username == "minhkhang.dg"))
            loans.Add(new("minhkhang.dg", "TL0003", "BS000076", DateTime.Today.AddDays(-12), DateTime.Today.AddDays(2)));
        return loans;
    }
    public Account? Authenticate(string username, string password) { lock (_gate) { var a=_accounts.FirstOrDefault(x=>x.Username.Equals(username,StringComparison.OrdinalIgnoreCase)&&!x.Locked); return a!=null&&Hasher.VerifyHashedPassword(a,a.Password,password)!=PasswordVerificationResult.Failed?a:null; } }
    public Account? FindAccount(string username) { lock (_gate) return _accounts.FirstOrDefault(a => a.Username == username); }
    public IReadOnlyList<Book> Books { get { lock (_gate) return _books.ToList(); } }
    public IReadOnlyList<Account> Accounts { get { lock (_gate) return _accounts.ToList(); } }
    public IReadOnlyList<Loan> Loans { get { lock (_gate) return _loans.ToList(); } }
    public IReadOnlyList<Reservation> Reservations { get { lock (_gate) { ExpireReservationsLocked(); return _reservations.ToList(); } } }
    public IReadOnlyList<SavedBookItem> GetSavedBooks(string username) { lock (_gate) { ExpireReservationsLocked(); return _savedBooks.Where(x=>x.Reader==username).Select(x=>_books.FirstOrDefault(b=>b.Id==x.BookId)).Where(b=>b is not null).Select(b=>{var reservation=_reservations.LastOrDefault(r=>r.Reader==username&&r.BookId==b!.Id&&IsReservationActive(r));var loan=_loans.LastOrDefault(l=>l.Reader==username&&l.BookId==b!.Id&&l.Returned is null);return new SavedBookItem(b!,reservation?.Status??(loan is not null?"Đang mượn":"Đã lưu"));}).ToList(); } }
    public IReadOnlyList<LogEntry> Logs { get { lock (_gate) return _logs.OrderByDescending(x => x.At).Take(30).ToList(); } }
    public IReadOnlyList<Supplier> Suppliers { get { lock (_gate) return _suppliers.ToList(); } }
    public IReadOnlyList<StockReceipt> StockReceipts { get { lock (_gate) return _stockReceipts.OrderByDescending(x=>x.ReceivedAt).ToList(); } }
    public IReadOnlyList<BookLiquidation> BookLiquidations { get { lock (_gate) return _bookLiquidations.OrderByDescending(x=>x.LiquidatedAt).ToList(); } }
    public void Log(string actor, string action) { lock (_gate) { _logs.Add(new(DateTime.Now, actor, action)); SaveLocked(); } }
    public bool AddBook(BookInput x) { lock (_gate) { if (string.IsNullOrWhiteSpace(x.Title) || x.Copies < 1) return false; var next=_books.Select(b=>int.TryParse(b.Id.AsSpan(2),out var n)?n:0).DefaultIfEmpty().Max()+1;var id = "TL" + next.ToString("D4");var book=new Book(id,x.Title,x.Author,x.Category,x.Year,string.IsNullOrWhiteSpace(x.Publisher)?"Thư viện SGU":x.Publisher,x.Shelf,x.Copies,x.Copies){ISBN=x.ISBN,Language=x.Language,Description=x.Description};_books.Add(book); SaveLocked(); return true; } }
    public bool AddAccount(AccountInput x) { lock (_gate) { if (string.IsNullOrWhiteSpace(x.Name)||string.IsNullOrWhiteSpace(x.Username)||x.Password.Length<8||!x.Password.Any(char.IsLetter)||!x.Password.Any(char.IsDigit)||!new[]{Roles.Admin,Roles.Librarian,Roles.Reader}.Contains(x.Role)||_accounts.Any(a=>a.Username.Equals(x.Username,StringComparison.OrdinalIgnoreCase))) return false; var prefix=x.Role==Roles.Admin?"AD":x.Role==Roles.Librarian?"TT":"DG";var permissions=x.Permissions.Intersect(LibraryPermissions.All).Distinct().ToArray(); var a=new Account(x.Username.Trim(),x.Name.Trim(),x.Role,"",x.Email.Trim(),prefix+(_accounts.Count+1).ToString("D4"),false,x.Phone,DateTime.Today.AddYears(1),0,permissions); _accounts.Add(a with {Password=Hasher.HashPassword(a,x.Password)}); SaveLocked(); return true; } }
    public bool CreateOrUpdateAdmin(AccountInput input,out bool updated) { lock (_gate) { updated=false;if(string.IsNullOrWhiteSpace(input.Name)||string.IsNullOrWhiteSpace(input.Username)||input.Password.Length<12||!input.Password.Any(char.IsLetter)||!input.Password.Any(char.IsDigit))return false;var index=_accounts.FindIndex(a=>a.Username.Equals(input.Username.Trim(),StringComparison.OrdinalIgnoreCase));if(index>=0){var existing=_accounts[index];if(existing.Role!=Roles.Admin)return false;_accounts[index]=existing with {Name=input.Name.Trim(),Email=input.Email.Trim(),Phone=input.Phone.Trim(),Locked=false,Permissions=LibraryPermissions.All};_accounts[index]=_accounts[index] with {Password=Hasher.HashPassword(_accounts[index],input.Password)};SaveLocked();updated=true;return true;}var account=new Account(input.Username.Trim(),input.Name.Trim(),Roles.Admin,"",input.Email.Trim(),"AD"+(_accounts.Count+1).ToString("D4"),false,input.Phone.Trim(),DateTime.Today.AddYears(1),0,LibraryPermissions.All);_accounts.Add(account with {Password=Hasher.HashPassword(account,input.Password)});SaveLocked();return true;} }
    public bool RegisterReader(AccountInput input) { lock (_gate) { if(string.IsNullOrWhiteSpace(input.Name)||string.IsNullOrWhiteSpace(input.Username)||string.IsNullOrWhiteSpace(input.Email)||input.Password.Length<8||!input.Password.Any(char.IsLetter)||!input.Password.Any(char.IsDigit)||input.Password!=input.ConfirmPassword||_accounts.Any(a=>a.Username.Equals(input.Username.Trim(),StringComparison.OrdinalIgnoreCase)||a.Email.Equals(input.Email.Trim(),StringComparison.OrdinalIgnoreCase)))return false;var account=new Account(input.Username.Trim(),input.Name.Trim(),Roles.Reader,"",input.Email.Trim(),"DG"+(_accounts.Count+1).ToString("D5"),false,input.Phone.Trim(),DateTime.Today.AddYears(1));_accounts.Add(account with {Password=Hasher.HashPassword(account,input.Password)});SaveLocked();return true;} }
    public bool SetAccountLocked(string username,bool locked) { lock (_gate) { var i=_accounts.FindIndex(a=>a.Username.Equals(username,StringComparison.OrdinalIgnoreCase));if(i<0)return false;if(locked&&_accounts[i].Role==Roles.Admin&&_accounts.Count(a=>a.Role==Roles.Admin&&!a.Locked)<=1)return false;_accounts[i]=_accounts[i] with {Locked=locked};SaveLocked();return true; } }
    public bool UpdateAccountPermissions(string username,string role,string[] permissions) { lock (_gate) { var i=_accounts.FindIndex(a=>a.Username.Equals(username,StringComparison.OrdinalIgnoreCase));if(i<0||!new[]{Roles.Admin,Roles.Librarian,Roles.Reader}.Contains(role))return false;if(_accounts[i].Role==Roles.Admin&&role!=Roles.Admin&&_accounts.Count(a=>a.Role==Roles.Admin&&!a.Locked)<=1)return false;var cleaned=permissions.Intersect(LibraryPermissions.All).Distinct().ToArray();_accounts[i]=_accounts[i] with {Role=role,Permissions=cleaned};SaveLocked();return true; } }
    public bool ResetAccountPassword(string username,out string temporaryPassword) { lock (_gate) { temporaryPassword=Guid.NewGuid().ToString("N")[..12]+"A1";var i=_accounts.FindIndex(a=>a.Username.Equals(username,StringComparison.OrdinalIgnoreCase));if(i<0)return false;var account=_accounts[i];_accounts[i]=account with {Password=Hasher.HashPassword(account,temporaryPassword)};SaveLocked();return true; } }
    public byte[] ExportSnapshot() { lock (_gate) { var data=new LibraryData(_accounts,_books,_loans,_logs,_reservations,_savedBooks,_suppliers,_stockReceipts,_bookLiquidations);return JsonSerializer.SerializeToUtf8Bytes(data,new JsonSerializerOptions{WriteIndented=true}); } }
    public bool RestoreSnapshot(byte[] snapshot) { lock (_gate) { try { var data=JsonSerializer.Deserialize<LibraryData>(snapshot);if(data?.Accounts is null||data.Books is null||data.Loans is null||data.Logs is null||data.Accounts.Count==0||!data.Accounts.Any(a=>a.Role==Roles.Admin))return false;_accounts.Clear();_accounts.AddRange(data.Accounts);_books.Clear();_books.AddRange(data.Books);_loans.Clear();_loans.AddRange(data.Loans);_logs.Clear();_logs.AddRange(data.Logs);_reservations.Clear();if(data.Reservations is not null)_reservations.AddRange(data.Reservations);_savedBooks.Clear();if(data.SavedBooks is not null)_savedBooks.AddRange(data.SavedBooks);_suppliers.Clear();if(data.Suppliers is not null)_suppliers.AddRange(data.Suppliers);_stockReceipts.Clear();if(data.StockReceipts is not null)_stockReceipts.AddRange(data.StockReceipts);_bookLiquidations.Clear();if(data.BookLiquidations is not null)_bookLiquidations.AddRange(data.BookLiquidations);SaveLocked();return true; } catch(JsonException) { return false; } } }
    public bool Borrow(string username,string bookId) { lock (_gate) { var b=_books.FirstOrDefault(x=>x.Id==bookId); if(b==null||b.Available<1||_loans.Count(x=>x.Reader==username&&x.Returned==null)>=5) return false; b=b with {Available=b.Available-1}; _books[_books.FindIndex(x=>x.Id==bookId)]=b; _loans.Add(new(username,bookId,"BS"+Guid.NewGuid().ToString("N")[..6].ToUpper(),DateTime.Today,DateTime.Today.AddDays(14))); SaveLocked(); return true; } }
    public Account? FindReader(string identifier) { lock (_gate) return _accounts.FirstOrDefault(a=>a.Role==Roles.Reader&&(a.Username.Equals(identifier,StringComparison.OrdinalIgnoreCase)||a.Code.Equals(identifier,StringComparison.OrdinalIgnoreCase))); }
    public bool IssueLoan(string readerIdentifier,string bookId,out string copyId,out string message) { lock (_gate) { copyId="";var ri=_accounts.FindIndex(a=>a.Role==Roles.Reader&&(a.Username.Equals(readerIdentifier,StringComparison.OrdinalIgnoreCase)||a.Code.Equals(readerIdentifier,StringComparison.OrdinalIgnoreCase)));if(ri<0){message="Không tìm thấy độc giả.";return false;}var reader=_accounts[ri];if(reader.Locked){message="Thẻ độc giả đang bị khóa.";return false;}if(reader.CardExpiresAt.HasValue&&reader.CardExpiresAt.Value.Date<DateTime.Today){message="Thẻ thư viện đã hết hạn.";return false;}if(reader.FineBalance>0){message="Độc giả còn nghĩa vụ tài chính chưa thanh toán.";return false;}if(_loans.Count(l=>l.Reader==reader.Username&&l.Returned is null)>=5){message="Độc giả đã đạt giới hạn 5 tài liệu đang mượn.";return false;}var bi=_books.FindIndex(b=>b.Id==bookId);if(bi<0||_books[bi].Available<1){message="Tài liệu không có bản sẵn sàng.";return false;}copyId=NextCopyBarcodeLocked(_books[bi]);_books[bi]=_books[bi] with {Available=_books[bi].Available-1};_loans.Add(new(reader.Username,bookId,copyId,DateTime.Today,DateTime.Today.AddDays(14)));EnsureSavedLocked(reader.Username,bookId);SaveLocked();message="Đã lập phiếu mượn thành công.";return true; } }
    public bool Return(string copyId) => ReturnDetailed(copyId,out _);
    public bool ReturnDetailed(string copyId,out decimal fine) { lock (_gate) { fine=0;var i=_loans.FindIndex(x=>x.CopyId==copyId&&x.Returned==null);if(i<0)return false;var loan=_loans[i];fine=Math.Max(0,(DateTime.Today-loan.Due.Date).Days)*2000m;_loans[i]=loan with {Returned=DateTime.Today};var bi=_books.FindIndex(x=>x.Id==loan.BookId);if(bi>=0)_books[bi]=_books[bi] with {Available=_books[bi].Available+1};var ai=_accounts.FindIndex(x=>x.Username==loan.Reader);if(ai>=0&&fine>0)_accounts[ai]=_accounts[ai] with {FineBalance=_accounts[ai].FineBalance+fine};SaveLocked();return true; } }
    public bool SetReaderLocked(string identifier,bool locked) { lock (_gate) { var i=_accounts.FindIndex(a=>a.Role==Roles.Reader&&(a.Username.Equals(identifier,StringComparison.OrdinalIgnoreCase)||a.Code.Equals(identifier,StringComparison.OrdinalIgnoreCase)));if(i<0)return false;_accounts[i]=_accounts[i] with {Locked=locked};SaveLocked();return true; } }
    public bool ExtendReaderCard(string identifier,int months=12) { lock (_gate) { var i=_accounts.FindIndex(a=>a.Role==Roles.Reader&&(a.Username.Equals(identifier,StringComparison.OrdinalIgnoreCase)||a.Code.Equals(identifier,StringComparison.OrdinalIgnoreCase)));if(i<0)return false;var current=_accounts[i].CardExpiresAt??DateTime.Today;_accounts[i]=_accounts[i] with {CardExpiresAt=(current<DateTime.Today?DateTime.Today:current).AddMonths(months)};SaveLocked();return true; } }
    public bool ReceiveStock(StockReceiptInput input,string librarian,out string message) { lock (_gate) { if(!_suppliers.Any(s=>s.Id==input.SupplierId&&s.Active)||input.Lines.Count==0||input.Lines.Any(l=>l.Quantity<1||l.UnitPrice<0||!_books.Any(b=>b.Id==l.BookId))){message="Kiểm tra nhà cung cấp, tài liệu, số lượng và đơn giá.";return false;}foreach(var line in input.Lines){var i=_books.FindIndex(b=>b.Id==line.BookId);_books[i]=_books[i] with {Copies=_books[i].Copies+line.Quantity,Available=_books[i].Available+line.Quantity};}var number="PN"+(_stockReceipts.Count+413).ToString("D6");var lines=input.Lines.Select(l=>new StockReceiptLine(l.BookId,l.Quantity,l.UnitPrice)).ToList();_stockReceipts.Add(new(number,input.SupplierId,librarian,DateTime.Now,lines,lines.Sum(l=>l.Quantity*l.UnitPrice)));SaveLocked();message="Đã nhập kho và cập nhật số bản sẵn có.";return true; } }
    public bool LiquidateBooks(BookLiquidationInput input,string librarian,out string message) { lock (_gate) { var allowedReasons=new[]{"Tài liệu hư hỏng","Tài liệu cũ, không còn phù hợp"};if(!_suppliers.Any(s=>s.Id==input.SupplierId&&s.Active)||!allowedReasons.Contains(input.Reason)||input.Lines.Count==0||input.Lines.Any(l=>l.Quantity<1||l.UnitPrice<0||!_books.Any(b=>b.Id==l.BookId))){message="Kiểm tra đại lý, lý do, tài liệu, số lượng và đơn giá thanh lý.";return false;}var requested=input.Lines.GroupBy(l=>l.BookId).ToDictionary(g=>g.Key,g=>g.Sum(l=>l.Quantity));if(requested.Any(pair=>_books.First(b=>b.Id==pair.Key).Available<pair.Value)){message="Số lượng thanh lý vượt quá số bản đang sẵn có. Không thể thanh lý tài liệu đang được mượn hoặc giữ chỗ.";return false;}foreach(var pair in requested){var i=_books.FindIndex(b=>b.Id==pair.Key);_books[i]=_books[i] with {Copies=_books[i].Copies-pair.Value,Available=_books[i].Available-pair.Value};}var lines=input.Lines.Select(l=>new BookLiquidationLine(l.BookId,l.Quantity,l.UnitPrice)).ToList();var entry=new BookLiquidation("TL"+(_bookLiquidations.Count+1).ToString("D6"),input.SupplierId,librarian,DateTime.Now,input.Reason,lines,lines.Sum(l=>l.Quantity*l.UnitPrice));_bookLiquidations.Add(entry);SaveLocked();message=$"Đã ghi nhận thanh lý {lines.Sum(l=>l.Quantity)} bản. Doanh thu thanh lý sách: {entry.Revenue:N0} đ.";return true; } }
    public bool Renew(string username,string copyId) { lock (_gate) { var i=_loans.FindIndex(x=>x.Reader==username&&x.CopyId==copyId&&x.Returned==null); if(i<0||_loans[i].Renewals>=2||_loans[i].Due<DateTime.Today)return false; _loans[i]=_loans[i] with {Due=_loans[i].Due.AddDays(7),Renewals=_loans[i].Renewals+1}; SaveLocked(); return true; } }
    public bool CanRenew(Loan loan) { lock (_gate) { ExpireReservationsLocked(); return loan.Returned==null&&loan.Due>=DateTime.Today&&loan.Renewals<2&&!_reservations.Any(r=>r.BookId==loan.BookId&&IsReservationActive(r)); } }
    public bool SaveBook(string username,string bookId) { lock (_gate) { if(!_books.Any(b=>b.Id==bookId))return false; var added=EnsureSavedLocked(username,bookId);if(added)SaveLocked();return added; } }
    public bool RemoveSavedBook(string username,string bookId) { lock (_gate) { var removed=_savedBooks.RemoveAll(x=>x.Reader==username&&x.BookId==bookId)>0;if(removed)SaveLocked();return removed; } }
    private bool EnsureSavedLocked(string username,string bookId) { if(_savedBooks.Any(x=>x.Reader==username&&x.BookId==bookId))return false;_savedBooks.Add(new(username,bookId));return true; }
    public bool AddReservation(string username,string bookId) { lock (_gate) { var book=_books.FirstOrDefault(x=>x.Id==bookId);if(book is null||_reservations.Any(r=>r.Reader==username&&r.BookId==bookId&&IsReservationActive(r))||_loans.Any(l=>l.Reader==username&&l.BookId==bookId&&l.Returned is null))return false;var id="DT"+(_reservations.Count+56).ToString("D6");_reservations.Add(new(id,username,bookId,DateTime.Now));EnsureSavedLocked(username,bookId);SaveLocked();return true; } }
    public bool MarkReservationReady(string id) { lock (_gate) { ExpireReservationsLocked();var i=_reservations.FindIndex(r=>r.Id==id&&(r.Status=="Chờ xử lý"||r.Status=="Đang chờ tài liệu"));if(i<0)return false;var r=_reservations[i];var ri=_accounts.FindIndex(a=>a.Username==r.Reader&&a.Role==Roles.Reader);var bookIndex=_books.FindIndex(b=>b.Id==r.BookId);var activeLoans=_loans.Count(l=>l.Reader==r.Reader&&l.Returned is null);var readyReservations=_reservations.Count(x=>x.Reader==r.Reader&&x.Status=="Sẵn sàng nhận");if(ri<0||_accounts[ri].Locked||_accounts[ri].FineBalance>0||(_accounts[ri].CardExpiresAt is { } cardExpiry&&cardExpiry.Date<DateTime.Today)||bookIndex<0||_books[bookIndex].Available<1||activeLoans+readyReservations>=5)return false;var barcode=NextCopyBarcodeLocked(_books[bookIndex]);_books[bookIndex]=_books[bookIndex] with {Available=_books[bookIndex].Available-1};var now=DateTime.Now;_reservations[i]=r with {Status="Sẵn sàng nhận",ReadyAt=now,ExpiresAt=now.AddDays(3),CopyBarcode=barcode};SaveLocked();return true; } }
    public bool FulfillReservation(string id) { lock (_gate) { ExpireReservationsLocked();var i=_reservations.FindIndex(r=>r.Id==id&&r.Status=="Sẵn sàng nhận");if(i<0)return false;var r=_reservations[i];if(_loans.Count(l=>l.Reader==r.Reader&&l.Returned is null)>=5)return false;var b=_books.First(x=>x.Id==r.BookId);var copy=r.CopyBarcode??NextCopyBarcodeLocked(b);_loans.Add(new(r.Reader,b.Id,copy,DateTime.Today,DateTime.Today.AddDays(14)));_reservations[i]=r with {Status="Đã nhận"};EnsureSavedLocked(r.Reader,b.Id);SaveLocked();return true; } }
    private string NextCopyBarcodeLocked(Book book){var used=_loans.Where(l=>l.BookId==book.Id&&l.Returned is null).Select(l=>l.CopyId).Concat(_reservations.Where(r=>r.BookId==book.Id&&r.Status=="Sẵn sàng nhận").Select(r=>r.CopyBarcode??"" )).ToHashSet(StringComparer.OrdinalIgnoreCase);var idNumber=int.TryParse(book.Id.AsSpan(2),out var n)?n:0;for(var i=1;i<=book.Copies;i++){var barcode=$"BS{idNumber:D4}{i:D2}";if(!used.Contains(barcode))return barcode;}return "BS"+Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();}
    public bool CancelReservation(string username,string id) { lock (_gate) { ExpireReservationsLocked();var i=_reservations.FindIndex(r=>r.Id==id&&r.Reader==username&&IsReservationActive(r));if(i<0)return false;ReleaseReservationCopyLocked(_reservations[i]);_reservations[i]=_reservations[i] with {Status="Đã hủy"};SaveLocked();return true; } }
    private static bool IsReservationActive(Reservation r)=>r.Status is "Chờ xử lý" or "Đang chờ tài liệu" or "Sẵn sàng nhận";
    private void ReleaseReservationCopyLocked(Reservation r) { if(r.Status!="Sẵn sàng nhận")return;var i=_books.FindIndex(b=>b.Id==r.BookId);if(i>=0)_books[i]=_books[i] with {Available=_books[i].Available+1}; }
    private void ExpireReservationsLocked() { var changed=false;for(var i=0;i<_reservations.Count;i++){var r=_reservations[i];if(r.Status=="Sẵn sàng nhận"&&r.ExpiresAt<=DateTime.Now){ReleaseReservationCopyLocked(r);_reservations[i]=r with {Status="Hết hạn"};changed=true;}}if(changed)SaveLocked(); }
    public bool UpdateReaderProfile(string username,ReaderProfileInput input,out string message) { lock (_gate) { var i=_accounts.FindIndex(a=>a.Username==username&&a.Role==Roles.Reader); if(i<0){message="Không tìm thấy hồ sơ độc giả.";return false;} var a=_accounts[i]; if(string.IsNullOrWhiteSpace(input.Email)||string.IsNullOrWhiteSpace(input.Phone)){message="Email và số điện thoại là bắt buộc.";return false;} if(!string.IsNullOrEmpty(input.NewPassword)){if(Hasher.VerifyHashedPassword(a,a.Password,input.CurrentPassword)==PasswordVerificationResult.Failed){message="Mật khẩu hiện tại chưa đúng.";return false;} if(input.NewPassword.Length<8||!input.NewPassword.Any(char.IsLetter)||!input.NewPassword.Any(char.IsDigit)){message="Mật khẩu mới cần ít nhất 8 ký tự, gồm chữ và số.";return false;} if(input.NewPassword!=input.ConfirmPassword){message="Hai lần nhập mật khẩu mới chưa khớp.";return false;} a=a with {Password=Hasher.HashPassword(a,input.NewPassword)};} _accounts[i]=a with {Email=input.Email.Trim(),Phone=input.Phone.Trim()}; SaveLocked();message="Đã cập nhật hồ sơ độc giả.";return true;} }
    private record SavedBookLink(string Reader,string BookId);
    private record LibraryData(List<Account> Accounts,List<Book> Books,List<Loan> Loans,List<LogEntry> Logs,List<Reservation>? Reservations=null,List<SavedBookLink>? SavedBooks=null,List<Supplier>? Suppliers=null,List<StockReceipt>? StockReceipts=null,List<BookLiquidation>? BookLiquidations=null);
}
