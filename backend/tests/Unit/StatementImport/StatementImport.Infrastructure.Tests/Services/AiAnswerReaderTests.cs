using FluentAssertions;
using StatementImport.Infrastructure.Services;

namespace StatementImport.Infrastructure.Tests.Services;

public class AiAnswerReaderTests
{
    private static readonly DateTime Now = new(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void GoodRows_SurviveBadOnes()
    {
        var result = AiAnswerReader.Read("""
            {"transactions": [
              {"date": "2026-12-05", "description": " Lunch ", "amount": 12.5, "currency": "usd", "suggestedCategoryName": "Dining Out"},
              {"date": "2026-12-06", "description": "Laptop", "amount": "$1,234.56"},
              {"date": "soon", "description": "No date", "amount": 1},
              {"date": "2031-01-01", "description": "Future", "amount": 1},
              {"date": "1999-01-01", "description": "Long ago", "amount": 1},
              {"date": "2026-12-05", "description": "", "amount": 1},
              {"date": "2026-12-05", "description": "Nothing", "amount": 0},
              {"date": "2026-12-05", "description": "Absurd", "amount": 99999999999},
              {"date": "2026-12-05", "description": "No amount", "amount": null},
              {"date": "2026-12-05", "description": "Euros", "amount": 1, "currency": "EUR"},
              "not a row"
            ]}
            """, "LUNCH 12.50 LAPTOP 1,234.56", Now);

        result.IsSuccess.Should().BeTrue();
        result.Value.LeftOutRows.Should().Be(9);
        result.Value.Transactions.Select(t => (t.Description, t.Amount, t.Currency, t.NeedsCheck)).Should().Equal(
            ("Lunch", 12.5m, "USD", false),
            ("Laptop", 1234.56m, "USD", false));
    }

    [Theory]
    [InlineData("4.50", "COFFEE 4.50", false)]
    [InlineData("50", "COFFEE 50", false)]
    [InlineData("0.99", "APP .99", false)]
    [InlineData("-20.00", "REFUND 20.00-", false)]
    [InlineData("45.00", "COFFEE 4.50", true)]
    [InlineData("128.27", "MARKET 128,27", false)]
    [InlineData("1234.50", "LAPTOP 1.234,50", false)]
    [InlineData("1234.50", "LAPTOP 1 234,50", false)]
    [InlineData("0.99", "APP 0,99", false)]
    [InlineData("4.50", "RENT 4,500.00", true)]
    [InlineData("128.27", "MARKET 128,72", true)]
    public void AmountsThatAreNotInTheStatement_NeedACheck(string amount, string text, bool needsCheck)
    {
        var json = $$"""{"transactions": [{"date": "2026-12-05", "description": "x", "amount": {{amount}}}]}""";

        AiAnswerReader.Read(json, text, Now).Value.Transactions.Single().NeedsCheck.Should().Be(needsCheck);
    }

    [Theory]
    [InlineData("128,27", 128.27)]
    [InlineData("1.234,50", 1234.50)]
    [InlineData("-20,00", -20)]
    [InlineData("1,234.50", 1234.50)]
    [InlineData("$1,234", 1234)]
    public void AmountsAsText_CanHaveADecimalComma(string amount, double expected)
    {
        var json = $$"""{"transactions": [{"date": "2026-12-05", "description": "x", "amount": "{{amount}}"}]}""";

        AiAnswerReader.Read(json, "", Now).Value.Transactions.Single().Amount.Should().Be((decimal)expected);
    }

    [Theory]
    [InlineData("", "StatementImport.AiParsingFailed")]
    [InlineData("""{"transactions": [{"date": """, "StatementImport.AiParsingFailed")]
    [InlineData("[]", "StatementImport.AiParsingFailed")]
    [InlineData("""{"transactions": []}""", "StatementImport.NoTransactions")]
    public void UnusableAnswers_Fail(string json, string code)
        => AiAnswerReader.Read(json, "", Now).Error.Code.Should().Be(code);
}
