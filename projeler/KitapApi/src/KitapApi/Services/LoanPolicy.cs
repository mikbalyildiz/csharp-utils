namespace KitapApi.Services;

/// <summary>
/// Business rules for lending. Kept free of storage concerns so it can be unit tested in isolation.
/// </summary>
public sealed class LoanPolicy
{
    public const int DefaultLoanDays = 14;
    public const int DefaultMaxActiveLoans = 3;
    public const decimal DefaultDailyLateFee = 5m;

    public int LoanDays { get; init; } = DefaultLoanDays;
    public int MaxActiveLoans { get; init; } = DefaultMaxActiveLoans;
    public decimal DailyLateFee { get; init; } = DefaultDailyLateFee;

    /// <summary>Returns the due date for a loan started at <paramref name="borrowedAt"/>.</summary>
    public DateTimeOffset DueDate(DateTimeOffset borrowedAt) => borrowedAt.AddDays(LoanDays);

    /// <summary>Whether a member with the given number of active loans may borrow another book.</summary>
    public bool CanBorrow(int activeLoanCount) => activeLoanCount < MaxActiveLoans;

    /// <summary>
    /// Number of full calendar days (UTC) the return is late. Returning on the due date is not late.
    /// </summary>
    public int LateDays(DateTimeOffset dueDate, DateTimeOffset returnedAt)
    {
        var days = (returnedAt.UtcDateTime.Date - dueDate.UtcDateTime.Date).Days;
        return Math.Max(0, days);
    }

    /// <summary>Late fee owed for a return; zero when returned on time.</summary>
    public decimal LateFee(DateTimeOffset dueDate, DateTimeOffset returnedAt) =>
        LateDays(dueDate, returnedAt) * DailyLateFee;
}
