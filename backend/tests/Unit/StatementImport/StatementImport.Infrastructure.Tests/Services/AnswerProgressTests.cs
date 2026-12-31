using FluentAssertions;
using StatementImport.Application.Abstractions;
using StatementImport.Infrastructure.Services;

namespace StatementImport.Infrastructure.Tests.Services;

public class AnswerProgressTests
{
    private const string Statement = "12/01  COFFEE\n4.50 | 12/02 MARKET 9.00 | 12/03 COFFEE 4.50 | Thank you.";

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(1000)]
    public void CountsFinishedTransactions_HoweverTheAnswerIsCutUp(int size)
    {
        const string answer = """
            {"transactions": [
              {"description": "Brace } and \" quote {", "originalText": "12/01 coffee 4.50"},
              {"description": "Market", "originalText": "12/02 MARKET 9.00"},
              {"description": "No original text"}
            ]}
            """;
        var progress = new AnswerProgress(Statement);

        var seen = answer.Chunk(size).Where(part => progress.Append(new string(part))).Select(_ => progress.Current.TransactionsFound).ToList();

        seen.Should().BeInAscendingOrder().And.EndWith(3);
        progress.Text.Should().Be(answer);
        progress.Current.Percent.Should().BeInRange(50, 65);
    }

    [Fact]
    public void Percent_NeverGoesBack_AndNeverSaysDone()
    {
        var progress = new AnswerProgress("A 1 B 2 C 3");

        progress.Append("""{"transactions": [{"originalText": "C 3"}""").Should().BeTrue();
        progress.Current.Should().Be(new ParsingProgress(1, 99));
        progress.Append(""", {"originalText": "A 1"}, {"originalText": "not there"}""").Should().BeTrue();
        progress.Current.Should().Be(new ParsingProgress(3, 99));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Sorry, I can't help with that. }}")]
    public void AnswerWithoutTransactions_CountsNothing(string? answer)
    {
        var progress = new AnswerProgress("");

        progress.Append(answer).Should().BeFalse();
        progress.Current.Should().Be(new ParsingProgress(0, 0));
    }
}
