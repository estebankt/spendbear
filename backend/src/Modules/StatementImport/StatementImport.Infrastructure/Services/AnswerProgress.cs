using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using StatementImport.Application.Abstractions;

namespace StatementImport.Infrastructure.Services;

/// <summary>
/// Collects the AI's answer while it is written, counts the finished transactions, and looks up how
/// far into the statement the latest one is.
/// </summary>
public sealed partial class AnswerProgress
{
    // {"transactions": [{...}, {...}]}: a transaction is an object inside the outer one
    private const int TransactionDepth = 2;
    private const int MaxPercent = 99;

    private readonly StringBuilder _answer = new();
    private readonly string _statement;
    private int _depth;
    private bool _inString;
    private bool _escaped;
    private int _rowStart;
    private int _position;

    public AnswerProgress(string statementText)
    {
        _statement = Normalize(statementText);
    }

    public string Text => _answer.ToString();
    public ParsingProgress Current { get; private set; } = new(0, 0);

    /// <summary>Adds the next part. True when it finished a transaction.</summary>
    public bool Append(string? part)
    {
        var before = Current.TransactionsFound;
        foreach (var character in part ?? string.Empty)
        {
            _answer.Append(character);
            if (_inString)
            {
                if (_escaped) _escaped = false;
                else if (character == '\\') _escaped = true;
                else if (character == '"') _inString = false;
            }
            else if (character == '"')
            {
                _inString = true;
            }
            else if (character == '{' && ++_depth == TransactionDepth)
            {
                _rowStart = _answer.Length - 1;
            }
            else if (character == '}' && _depth-- == TransactionDepth)
            {
                CountRow(_answer.ToString(_rowStart, _answer.Length - _rowStart));
            }
        }
        return Current.TransactionsFound > before;
    }

    private void CountRow(string json)
    {
        // Only forwards: a shop's name can also be in an earlier line
        if (OriginalText(json) is { Length: > 0 } original
            && _statement.IndexOf(original, _position, StringComparison.OrdinalIgnoreCase) is >= 0 and var index)
            _position = index + original.Length;

        var percent = _statement.Length == 0 ? 0 : (int)(100L * _position / _statement.Length);
        Current = new ParsingProgress(Current.TransactionsFound + 1, Math.Min(MaxPercent, percent));
    }

    private static string? OriginalText(string json)
    {
        try
        {
            using var row = JsonDocument.Parse(json);
            return row.RootElement.TryGetProperty("originalText", out var text) && text.ValueKind == JsonValueKind.String
                ? Normalize(text.GetString()!)
                : null;
        }
        catch (JsonException)
        {
            return null; // AiAnswerReader decides what to do with the whole answer
        }
    }

    // The AI doesn't always copy spaces and line breaks exactly
    private static string Normalize(string text) => Whitespace().Replace(text, " ").Trim();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
