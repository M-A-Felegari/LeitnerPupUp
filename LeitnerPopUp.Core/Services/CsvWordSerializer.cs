using System.Globalization;
using System.Text;
using LeitnerPopUp.Core.Entities;

namespace LeitnerPopUp.Core.Services;

internal static class CsvWordSerializer
{
    private const string DateFormat = "O";
    private const string NextReviewDateFormat = "yyyy-MM-dd";
    private static readonly string[] Header =
    [
        "Text",
        "Translation",
        "Level",
        "CreatedAtUtc",
        "LastReviewedAtUtc",
        "NextReviewAtUtc"
    ];

    public static string Serialize(IEnumerable<WordCard> words)
    {
        var builder = new StringBuilder();
        builder.AppendLine(string.Join(",", Header));

        foreach (var word in words)
        {
            builder.AppendLine(string.Join(",",
                Escape(word.Text),
                Escape(word.Translation ?? string.Empty),
                word.Level.ToString(CultureInfo.InvariantCulture),
                Escape(word.CreatedAtUtc.ToString(DateFormat, CultureInfo.InvariantCulture)),
                Escape(word.LastReviewedAtUtc?.ToString(DateFormat, CultureInfo.InvariantCulture) ?? string.Empty),
                Escape(word.NextReviewAtUtc.ToString(NextReviewDateFormat, CultureInfo.InvariantCulture))));
        }

        return builder.ToString();
    }

    public static IReadOnlyList<string[]> Parse(string csvContent)
    {
        var rows = new List<string[]>();
        if (string.IsNullOrWhiteSpace(csvContent))
        {
            return rows;
        }

        var currentField = new StringBuilder();
        var currentRow = new List<string>();
        var inQuotes = false;

        for (var i = 0; i < csvContent.Length; i++)
        {
            var c = csvContent[i];

            if (inQuotes)
            {
                if (c == '"')
                {
                    var nextIsQuote = i + 1 < csvContent.Length && csvContent[i + 1] == '"';
                    if (nextIsQuote)
                    {
                        currentField.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    currentField.Append(c);
                }

                continue;
            }

            switch (c)
            {
                case '"':
                    inQuotes = true;
                    break;
                case ',':
                    currentRow.Add(currentField.ToString());
                    currentField.Clear();
                    break;
                case '\r':
                    break;
                case '\n':
                    currentRow.Add(currentField.ToString());
                    currentField.Clear();
                    rows.Add(currentRow.ToArray());
                    currentRow.Clear();
                    break;
                default:
                    currentField.Append(c);
                    break;
            }
        }

        if (currentField.Length > 0 || currentRow.Count > 0)
        {
            currentRow.Add(currentField.ToString());
            rows.Add(currentRow.ToArray());
        }

        return rows;
    }

    private static string Escape(string value)
    {
        if (value.IndexOfAny([',', '"', '\n', '\r']) < 0)
        {
            return value;
        }

        return $"\"{value.Replace("\"", "\"\"")}\"";
    }
}
