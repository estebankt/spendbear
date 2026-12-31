using FluentAssertions;
using SpendBear.SharedKernel;
using StatementImport.Application.Services;
using StatementImport.Domain.Entities;

namespace StatementImport.Application.Tests.Services;

public class DuplicateFinderTests
{
    [Theory]
    [InlineData(5, 5.00, "USD", false, true)]   // same day
    [InlineData(8, 5.00, "USD", false, true)]   // three days later
    [InlineData(9, 5.00, "USD", false, false)]  // four days later
    [InlineData(5, 5.01, "USD", false, false)]
    [InlineData(5, 5.00, "EUR", false, false)]
    [InlineData(5, 5.00, "USD", true, false)]   // money in, not out
    public void Matches_SameAmountWithinThreeDays(int day, double amount, string currency, bool isIncome, bool expected)
    {
        var row = Row(5, 5.00m, "Lunch");

        DuplicateFinder.Find([row], [Entry(day, (decimal)amount, "Card payment", currency, isIncome)])
            .ContainsKey(row.Id).Should().Be(expected);
    }

    [Fact]
    public void EachLedgerEntry_MatchesOneRow_TheMostAlikeOne()
    {
        var other = Row(5, 5m, "Bakery");
        var same = Row(5, 5m, "coffee shop");
        var entry = Entry(5, 5m, "Coffee Shop");

        var matches = DuplicateFinder.Find([other, same], [entry]);

        matches.Should().ContainSingle().Which.Key.Should().Be(same.Id);
        DuplicateFinder.IsCertain(same, entry).Should().BeTrue();
        DuplicateFinder.IsCertain(other, entry).Should().BeFalse();
    }

    [Fact]
    public void SameDayFromAStatement_IsCertain_HoweverItIsWorded()
    {
        var entry = Entry(5, 5m, "Steam Games") with { IsImported = true };

        DuplicateFinder.IsCertain(Row(5, 5m, "Steamgames.com"), entry).Should().BeTrue();
        DuplicateFinder.IsCertain(Row(6, 5m, "Steamgames.com"), entry).Should().BeFalse();
        DuplicateFinder.IsCertain(Row(5, 5m, "Steamgames.com"), entry with { IsImported = false }).Should().BeFalse();
    }

    [Fact]
    public void Refunds_MatchIncome()
    {
        var refund = Row(5, -20m, "Refund");

        DuplicateFinder.Find([refund], [Entry(5, 20m, "Refund", isIncome: true)]).Should().ContainKey(refund.Id);
    }

    private static ParsedTransaction Row(int day, decimal amount, string description)
        => new(Guid.NewGuid(), new DateTime(2026, 12, day, 0, 0, 0, DateTimeKind.Utc), description, amount, "USD", Guid.NewGuid(), null);

    private static LedgerEntry Entry(int day, decimal amount, string description, string currency = "USD", bool isIncome = false)
        => new(Guid.NewGuid(), new DateOnly(2026, 12, day), description, amount, currency, isIncome);
}
