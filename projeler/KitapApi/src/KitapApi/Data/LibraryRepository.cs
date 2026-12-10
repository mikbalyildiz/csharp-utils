using System.Text.Json;
using KitapApi.Models;
using KitapApi.Services;

namespace KitapApi.Data;

/// <summary>Outcome of a loan operation; <see cref="Error"/> is set when the operation was rejected.</summary>
public sealed record LoanResult(Odunc? Loan, LoanError? Error)
{
    public static LoanResult Ok(Odunc loan) => new(loan, null);
    public static LoanResult Fail(LoanError error, string detail) => new(null, error) { Detail = detail };
    public string? Detail { get; init; }
}

public enum LoanError
{
    BookNotFound,
    MemberNotFound,
    LoanNotFound,
    BookAlreadyLent,
    MemberLimitReached,
    AlreadyReturned
}

/// <summary>
/// Thread-safe in-memory store for books, members and loans. Every mutation is persisted
/// to a JSON file so the data survives restarts.
/// </summary>
public sealed class LibraryRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly object _gate = new();
    private readonly string? _filePath;
    private readonly LoanPolicy _policy;
    private readonly TimeProvider _clock;
    private State _state;

    public LibraryRepository(string? filePath, LoanPolicy policy, TimeProvider clock)
    {
        _filePath = filePath;
        _policy = policy;
        _clock = clock;
        _state = Load(filePath) ?? Seed();
    }

    // ---- Books -------------------------------------------------------------

    public IReadOnlyList<Kitap> GetBooks()
    {
        lock (_gate) return _state.Kitaplar.Select(Clone).ToList();
    }

    public Kitap? GetBook(int id)
    {
        lock (_gate)
        {
            var book = _state.Kitaplar.Find(k => k.Id == id);
            return book is null ? null : Clone(book);
        }
    }

    public Kitap AddBook(KitapIstek request)
    {
        lock (_gate)
        {
            var book = new Kitap { Id = NextId(_state.Kitaplar.Select(k => k.Id)) };
            Apply(book, request);
            _state.Kitaplar.Add(book);
            Save();
            return Clone(book);
        }
    }

    public Kitap? UpdateBook(int id, KitapIstek request)
    {
        lock (_gate)
        {
            var book = _state.Kitaplar.Find(k => k.Id == id);
            if (book is null) return null;
            Apply(book, request);
            Save();
            return Clone(book);
        }
    }

    /// <summary>Deletes a book. Returns false if it does not exist; throws if it is currently lent.</summary>
    public bool DeleteBook(int id)
    {
        lock (_gate)
        {
            if (_state.Kitaplar.Find(k => k.Id == id) is null) return false;
            if (_state.Oduncler.Any(o => o.KitapId == id && o.Aktif))
                throw new InvalidOperationException("Ödünçte olan bir kitap silinemez.");
            _state.Kitaplar.RemoveAll(k => k.Id == id);
            Save();
            return true;
        }
    }

    public bool IsBookLent(int id)
    {
        lock (_gate) return _state.Oduncler.Any(o => o.KitapId == id && o.Aktif);
    }

    // ---- Members -----------------------------------------------------------

    public IReadOnlyList<Uye> GetMembers()
    {
        lock (_gate) return _state.Uyeler.Select(Clone).ToList();
    }

    public Uye? GetMember(int id)
    {
        lock (_gate)
        {
            var member = _state.Uyeler.Find(u => u.Id == id);
            return member is null ? null : Clone(member);
        }
    }

    public Uye AddMember(UyeIstek request)
    {
        lock (_gate)
        {
            var member = new Uye { Id = NextId(_state.Uyeler.Select(u => u.Id)) };
            Apply(member, request);
            _state.Uyeler.Add(member);
            Save();
            return Clone(member);
        }
    }

    public Uye? UpdateMember(int id, UyeIstek request)
    {
        lock (_gate)
        {
            var member = _state.Uyeler.Find(u => u.Id == id);
            if (member is null) return null;
            Apply(member, request);
            Save();
            return Clone(member);
        }
    }

    /// <summary>Deletes a member. Returns false if it does not exist; throws if they hold active loans.</summary>
    public bool DeleteMember(int id)
    {
        lock (_gate)
        {
            if (_state.Uyeler.Find(u => u.Id == id) is null) return false;
            if (_state.Oduncler.Any(o => o.UyeId == id && o.Aktif))
                throw new InvalidOperationException("Aktif ödüncü olan bir üye silinemez.");
            _state.Uyeler.RemoveAll(u => u.Id == id);
            Save();
            return true;
        }
    }

    // ---- Loans -------------------------------------------------------------

    public IReadOnlyList<Odunc> GetLoans()
    {
        lock (_gate) return _state.Oduncler.Select(Clone).ToList();
    }

    public LoanResult Borrow(int bookId, int memberId)
    {
        lock (_gate)
        {
            if (_state.Kitaplar.Find(k => k.Id == bookId) is null)
                return LoanResult.Fail(LoanError.BookNotFound, $"Kitap bulunamadı: {bookId}");
            if (_state.Uyeler.Find(u => u.Id == memberId) is null)
                return LoanResult.Fail(LoanError.MemberNotFound, $"Üye bulunamadı: {memberId}");
            if (_state.Oduncler.Any(o => o.KitapId == bookId && o.Aktif))
                return LoanResult.Fail(LoanError.BookAlreadyLent, "Bu kitap zaten ödünç verilmiş.");

            var active = _state.Oduncler.Count(o => o.UyeId == memberId && o.Aktif);
            if (!_policy.CanBorrow(active))
                return LoanResult.Fail(LoanError.MemberLimitReached,
                    $"Bir üye en fazla {_policy.MaxActiveLoans} kitap ödünç alabilir.");

            var now = _clock.GetUtcNow();
            var loan = new Odunc
            {
                Id = NextId(_state.Oduncler.Select(o => o.Id)),
                KitapId = bookId,
                UyeId = memberId,
                OduncTarihi = now,
                SonTeslimTarihi = _policy.DueDate(now)
            };
            _state.Oduncler.Add(loan);
            Save();
            return LoanResult.Ok(Clone(loan));
        }
    }

    public LoanResult Return(int loanId)
    {
        lock (_gate)
        {
            var loan = _state.Oduncler.Find(o => o.Id == loanId);
            if (loan is null)
                return LoanResult.Fail(LoanError.LoanNotFound, $"Ödünç kaydı bulunamadı: {loanId}");
            if (!loan.Aktif)
                return LoanResult.Fail(LoanError.AlreadyReturned, "Bu kitap zaten iade edilmiş.");

            var now = _clock.GetUtcNow();
            loan.IadeTarihi = now;
            loan.GecikmeUcreti = _policy.LateFee(loan.SonTeslimTarihi, now);
            Save();
            return LoanResult.Ok(Clone(loan));
        }
    }

    // ---- Helpers -----------------------------------------------------------

    private static int NextId(IEnumerable<int> ids) => ids.DefaultIfEmpty(0).Max() + 1;

    private static void Apply(Kitap book, KitapIstek r)
    {
        book.Baslik = r.Baslik!.Trim();
        book.Yazar = r.Yazar!.Trim();
        book.Yil = r.Yil;
        book.Isbn = string.IsNullOrWhiteSpace(r.Isbn) ? null : r.Isbn.Trim();
    }

    private static void Apply(Uye member, UyeIstek r)
    {
        member.AdSoyad = r.AdSoyad!.Trim();
        member.Eposta = r.Eposta!.Trim();
    }

    // Returned objects are copies so callers can never mutate shared state outside the lock.
    private static Kitap Clone(Kitap k) => new() { Id = k.Id, Baslik = k.Baslik, Yazar = k.Yazar, Yil = k.Yil, Isbn = k.Isbn };
    private static Uye Clone(Uye u) => new() { Id = u.Id, AdSoyad = u.AdSoyad, Eposta = u.Eposta };
    private static Odunc Clone(Odunc o) => new()
    {
        Id = o.Id, KitapId = o.KitapId, UyeId = o.UyeId, OduncTarihi = o.OduncTarihi,
        SonTeslimTarihi = o.SonTeslimTarihi, IadeTarihi = o.IadeTarihi, GecikmeUcreti = o.GecikmeUcreti
    };

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(_filePath)) return;

        var directory = Path.GetDirectoryName(Path.GetFullPath(_filePath));
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

        // Write to a temp file first so a crash never leaves a half-written data file behind.
        var tempPath = _filePath + ".tmp";
        File.WriteAllText(tempPath, JsonSerializer.Serialize(_state, JsonOptions));
        File.Move(tempPath, _filePath, overwrite: true);
    }

    private static State? Load(string? filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath)) return null;
        return JsonSerializer.Deserialize<State>(File.ReadAllText(filePath), JsonOptions);
    }

    private static State Seed() => new()
    {
        Kitaplar =
        [
            new() { Id = 1, Baslik = "Tutunamayanlar", Yazar = "Oğuz Atay", Yil = 1972 },
            new() { Id = 2, Baslik = "İnce Memed", Yazar = "Yaşar Kemal", Yil = 1955 },
            new() { Id = 3, Baslik = "Saatleri Ayarlama Enstitüsü", Yazar = "Ahmet Hamdi Tanpınar", Yil = 1961 },
            new() { Id = 4, Baslik = "Kürk Mantolu Madonna", Yazar = "Sabahattin Ali", Yil = 1943 },
            new() { Id = 5, Baslik = "Aşk-ı Memnu", Yazar = "Halit Ziya Uşaklıgil", Yil = 1900 },
            new() { Id = 6, Baslik = "Çalıkuşu", Yazar = "Reşat Nuri Güntekin", Yil = 1922 },
            new() { Id = 7, Baslik = "Sinekli Bakkal", Yazar = "Halide Edib Adıvar", Yil = 1936 },
            new() { Id = 8, Baslik = "Huzur", Yazar = "Ahmet Hamdi Tanpınar", Yil = 1949 },
            new() { Id = 9, Baslik = "Yaban", Yazar = "Yakup Kadri Karaosmanoğlu", Yil = 1932 },
            new() { Id = 10, Baslik = "Kuyucaklı Yusuf", Yazar = "Sabahattin Ali", Yil = 1937 }
        ],
        Uyeler =
        [
            new() { Id = 1, AdSoyad = "Ayşe Yılmaz", Eposta = "ayse@example.com" },
            new() { Id = 2, AdSoyad = "Mehmet Demir", Eposta = "mehmet@example.com" }
        ]
    };

    /// <summary>Serializable snapshot of the whole library.</summary>
    private sealed class State
    {
        public List<Kitap> Kitaplar { get; set; } = [];
        public List<Uye> Uyeler { get; set; } = [];
        public List<Odunc> Oduncler { get; set; } = [];
    }
}
