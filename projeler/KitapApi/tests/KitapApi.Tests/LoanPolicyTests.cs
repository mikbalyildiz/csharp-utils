using KitapApi.Data;
using KitapApi.Models;
using KitapApi.Services;

namespace KitapApi.Tests;

public class LoanPolicyTests
{
    private static readonly DateTimeOffset Start = new(2024, 3, 1, 10, 0, 0, TimeSpan.Zero);
    private readonly LoanPolicy _policy = new();

    [Fact]
    public void DueDate_IsFourteenDaysLater_ByDefault()
    {
        Assert.Equal(Start.AddDays(14), _policy.DueDate(Start));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(2, true)]
    [InlineData(3, false)]
    [InlineData(4, false)]
    public void CanBorrow_RespectsMaxActiveLoans(int active, bool expected)
    {
        Assert.Equal(expected, _policy.CanBorrow(active));
    }

    [Theory]
    [InlineData(-3, 0)]
    [InlineData(0, 0)]
    [InlineData(1, 5)]
    [InlineData(7, 35)]
    public void LateFee_IsChargedPerLateDay(int daysAfterDue, decimal expected)
    {
        var due = _policy.DueDate(Start);
        Assert.Equal(expected, _policy.LateFee(due, due.AddDays(daysAfterDue)));
    }

    [Fact]
    public void LateFee_UsesConfiguredDailyRate()
    {
        var policy = new LoanPolicy { DailyLateFee = 2.5m };
        var due = policy.DueDate(Start);
        Assert.Equal(10m, policy.LateFee(due, due.AddDays(4)));
    }
}

public class LibraryRepositoryTests
{
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2024, 3, 1, 10, 0, 0, TimeSpan.Zero));
    private readonly LibraryRepository _repo;

    public LibraryRepositoryTests()
    {
        _repo = new LibraryRepository(null, new LoanPolicy(), _clock);
    }

    [Fact]
    public void Seed_ContainsTenBooks()
    {
        Assert.Equal(10, _repo.GetBooks().Count);
    }

    [Fact]
    public void Borrow_SameBookTwice_IsRejected()
    {
        Assert.Null(_repo.Borrow(1, 1).Error);
        Assert.Equal(LoanError.BookAlreadyLent, _repo.Borrow(1, 2).Error);
    }

    [Fact]
    public void Borrow_FourthActiveLoan_IsRejected()
    {
        for (var bookId = 1; bookId <= 3; bookId++)
            Assert.Null(_repo.Borrow(bookId, 1).Error);

        Assert.Equal(LoanError.MemberLimitReached, _repo.Borrow(4, 1).Error);
    }

    [Fact]
    public void Return_FreesASlotAndTheBook()
    {
        var loans = Enumerable.Range(1, 3).Select(id => _repo.Borrow(id, 1).Loan!).ToList();
        _repo.Return(loans[0].Id);

        Assert.Null(_repo.Borrow(4, 1).Error);
        Assert.Null(_repo.Borrow(1, 2).Error);
    }

    [Fact]
    public void Return_Late_ChargesFee()
    {
        var loan = _repo.Borrow(1, 1).Loan!;
        _clock.Advance(TimeSpan.FromDays(14 + 3));

        var returned = _repo.Return(loan.Id).Loan!;

        Assert.Equal(15m, returned.GecikmeUcreti);
        Assert.False(returned.Aktif);
    }

    [Fact]
    public void Return_Twice_IsRejected()
    {
        var loan = _repo.Borrow(1, 1).Loan!;
        _repo.Return(loan.Id);
        Assert.Equal(LoanError.AlreadyReturned, _repo.Return(loan.Id).Error);
    }

    [Fact]
    public void DeleteBook_WhileLent_Throws()
    {
        _repo.Borrow(1, 1);
        Assert.Throws<InvalidOperationException>(() => _repo.DeleteBook(1));
    }

    [Fact]
    public void Changes_ArePersistedToJsonFile()
    {
        var path = Path.Combine(Path.GetTempPath(), $"kitapapi-{Guid.NewGuid():N}.json");
        try
        {
            var first = new LibraryRepository(path, new LoanPolicy(), _clock);
            first.AddBook(new KitapIstek("Bereketli Topraklar Üzerinde", "Orhan Kemal", 1954, null));

            var second = new LibraryRepository(path, new LoanPolicy(), _clock);
            Assert.Contains(second.GetBooks(), k => k.Baslik == "Bereketli Topraklar Üzerinde");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void ConcurrentBorrows_OfSameBook_OnlyOneSucceeds()
    {
        var results = new System.Collections.Concurrent.ConcurrentBag<LoanResult>();
        Parallel.For(0, 20, i => results.Add(_repo.Borrow(5, i % 2 + 1)));
        Assert.Single(results, r => r.Error is null);
    }
}
