using System;
using System.Collections.Generic;
using System.Linq;
using Library.Domain;

namespace Library.Domain.Services;

// Domain service: decides whether a member may borrow a set of books and for how long,
// a rule that spans the Member and Book aggregates.
// Intended violation C10: the service keeps state between calls (configurable limits,
// a daily counter and a per-member rejection log) instead of being stateless.
public class LoanPolicyService
{
    public int MaxBooksBasic { get; set; } = 3;
    public int MaxBooksPremium { get; set; } = 8;
    public int DailyLoanLimit { get; set; } = 500;

    private DateTime _currentDay = DateTime.MinValue;
    private int _loansApprovedToday;
    private readonly Dictionary<Guid, int> _rejectionsByMember = new();

    public int LoanPeriodDays(Member member) =>
        member.Tier == MembershipTier.Premium ? 28 : 14;

    public int MaxRenewals(Member member) =>
        member.Tier == MembershipTier.Premium ? 3 : 1;

    public int MaxBooksFor(Member member) =>
        member.Tier == MembershipTier.Premium ? MaxBooksPremium : MaxBooksBasic;

    public int RejectionsFor(Guid memberId) =>
        _rejectionsByMember.TryGetValue(memberId, out var count) ? count : 0;

    public void EnsureCanBorrow(Member member, IReadOnlyCollection<Book> books, DateTime now)
    {
        if (member is null) throw new ArgumentNullException(nameof(member));
        if (books is null || books.Count == 0)
            throw new ArgumentException("At least one book is required.", nameof(books));

        RollDay(now);

        if (member.IsSuspended)
            Reject(member, $"Member {member.FullName()} is suspended.");
        if (member.HasUnpaidFine())
            Reject(member, $"Member {member.FullName()} has unpaid fines.");
        if (member.HasOverdueLoan(now))
            Reject(member, $"Member {member.FullName()} has overdue books.");
        if (member.BooksOnLoan() + books.Count > MaxBooksFor(member))
            Reject(member, $"Member {member.FullName()} may hold at most {MaxBooksFor(member)} books.");
        if (books.Select(b => b.Id).Distinct().Count() != books.Count)
            Reject(member, "The same title cannot be borrowed twice in one loan.");

        var unavailable = books.FirstOrDefault(b => !b.HasAvailableCopy());
        if (unavailable is not null)
            Reject(member, $"No copy of '{unavailable.Title}' is available.");
        if (_loansApprovedToday >= DailyLoanLimit)
            Reject(member, "The library reached its daily loan limit.");

        _loansApprovedToday++;
    }

    private void RollDay(DateTime now)
    {
        if (now.Date == _currentDay) return;
        _currentDay = now.Date;
        _loansApprovedToday = 0;
    }

    private void Reject(Member member, string reason)
    {
        _rejectionsByMember[member.Id] = RejectionsFor(member.Id) + 1;
        throw new InvalidOperationException(reason);
    }
}
