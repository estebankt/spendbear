using SpendBear.SharedKernel;
using StatementImport.Domain.Entities;

namespace StatementImport.Application.Services;

/// <summary>Finds rows that are probably in the ledger already.</summary>
public static class DuplicateFinder
{
    // A purchase entered by hand can be a few days before the bank's date
    public const int DaysApart = 3;

    /// <summary>
    /// The matching ledger entry by row id. Each entry matches one row at most, so two equal
    /// coffees on a statement don't both match the one in the ledger.
    /// </summary>
    public static Dictionary<Guid, LedgerEntry> Find(
        IEnumerable<ParsedTransaction> rows,
        IEnumerable<LedgerEntry> ledger)
    {
        var pairs =
            from row in rows
            join entry in ledger
                on (Math.Abs(row.Amount), row.Amount < 0, row.Currency)
                equals (entry.Amount, entry.IsIncome, entry.Currency)
            let days = Math.Abs(DateOnly.FromDateTime(row.Date).DayNumber - entry.Date.DayNumber)
            where days <= DaysApart
            orderby days, SameDescription(row, entry) ? 0 : 1
            select (row, entry);

        var matches = new Dictionary<Guid, LedgerEntry>();
        var taken = new HashSet<Guid>();
        foreach (var (row, entry) in pairs)
        {
            if (!matches.ContainsKey(row.Id) && taken.Add(entry.Id))
                matches[row.Id] = entry;
        }
        return matches;
    }

    /// <summary>
    /// Same day too, and the same description or from a statement: almost certainly the same statement
    /// again. The AI doesn't always word a description the same way, so for those it can't count.
    /// </summary>
    public static bool IsCertain(ParsedTransaction row, LedgerEntry entry)
        => DateOnly.FromDateTime(row.Date) == entry.Date && (entry.IsImported || SameDescription(row, entry));

    private static bool SameDescription(ParsedTransaction row, LedgerEntry entry)
        => string.Equals(row.Description.Trim(), entry.Description.Trim(), StringComparison.OrdinalIgnoreCase);
}
