using System;
using System.Collections.Generic;
using System.Linq;
using Library.Domain;

namespace Library.Domain.Services;

// Domain service: works out the fine for books returned late or damaged. Stateless.
// Intended violation C19: it works on LoanItem (an internal part of the Loan aggregate)
// directly, and even returns it, instead of going through the Loan root.
public class FineCalculationService
{
    private const string Currency = "IDR";
    private const decimal DailyRate = 2_000m;
    private const decimal DamageSurcharge = 50_000m;
    private const decimal MaxFinePerItem = 150_000m;

    public Money CalculateFine(LoanItem item, DateTime now)
    {
        if (item is null) throw new ArgumentNullException(nameof(item));

        var late = new Money(DailyRate, Currency).Multiply(item.DaysOverdue(now));
        var damage = item.ConditionOnReturn == CopyCondition.Damaged
            ? new Money(DamageSurcharge, Currency)
            : Money.Zero(Currency);

        return late.Add(damage).Min(new Money(MaxFinePerItem, Currency));
    }

    public Money CalculateTotalFine(IEnumerable<LoanItem> items, DateTime now)
    {
        if (items is null) throw new ArgumentNullException(nameof(items));
        return items.Aggregate(Money.Zero(Currency), (sum, item) => sum.Add(CalculateFine(item, now)));
    }

    // Returns the item behind the root's back and fines the loan for it.
    public Money SettleReturn(Loan loan, LoanItem item, CopyCondition condition, DateTime now)
    {
        if (loan is null) throw new ArgumentNullException(nameof(loan));
        if (item is null) throw new ArgumentNullException(nameof(item));

        item.Return(condition, now);
        var fine = CalculateFine(item, now);
        loan.IssueFine(fine, now);
        return fine;
    }

    public LoanItem? FindMostOverdue(Loan loan, DateTime now) =>
        loan.Items.Where(i => i.IsOverdue(now)).OrderByDescending(i => i.DaysOverdue(now)).FirstOrDefault();
}
