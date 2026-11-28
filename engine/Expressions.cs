using System.Globalization;
using System.Text.RegularExpressions;

namespace LiveEngine;

/// <summary>The small expression language of process definitions.</summary>
public static partial class Expressions
{
    /// <summary>Replaces every <c>${name}</c> with the value of that variable.</summary>
    public static string Render(string? template, IReadOnlyDictionary<string, string> variables) =>
        Placeholder().Replace(template ?? "", m => variables.GetValueOrDefault(m.Groups[1].Value, ""));

    /// <summary>
    /// Evaluates clauses joined by <c>&amp;&amp;</c>. A clause is <c>variable operator value</c>, with
    /// the operators ==, !=, &lt;, &lt;=, &gt; and &gt;=. The ordering operators compare numbers.
    /// </summary>
    public static bool IsTrue(string condition, IReadOnlyDictionary<string, string> variables) =>
        condition.Split("&&").All(clause => IsClauseTrue(clause.Trim(), variables));

    private static bool IsClauseTrue(string clause, IReadOnlyDictionary<string, string> variables)
    {
        var match = Clause().Match(clause);
        if (!match.Success)
        {
            throw new FormatException($"Cannot parse the condition '{clause}'.");
        }

        var left = variables.GetValueOrDefault(match.Groups[1].Value, "");
        var right = match.Groups[3].Value.Trim();
        return match.Groups[2].Value switch
        {
            "==" => left == right,
            "!=" => left != right,
            "<" => Number(left) < Number(right),
            "<=" => Number(left) <= Number(right),
            ">" => Number(left) > Number(right),
            _ => Number(left) >= Number(right),
        };
    }

    private static decimal Number(string text) =>
        decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var number)
            ? number
            : throw new FormatException($"'{text}' is not a number.");

    [GeneratedRegex(@"\$\{(\w+)\}")]
    private static partial Regex Placeholder();

    [GeneratedRegex(@"^(\w+)\s*(==|!=|<=|>=|<|>)\s*(.+)$")]
    private static partial Regex Clause();
}
