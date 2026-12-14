namespace SportMate.Application.Common;

/// <summary>
/// Free-text search in list filters: "contains" matching with SQL LIKE. On MySQL the columns' collation makes
/// it ignore case and Vietnamese accents.
/// </summary>
internal static class SearchText
{
    public const int MaxLength = 100;

    /// <summary>The escape character used in <see cref="ContainsPattern"/>.</summary>
    public const string Escape = "\\";

    /// <summary>The trimmed text, or null when empty. Too long a text is a validation error on <paramref name="field"/>.</summary>
    public static string? Normalize(string? value, string field, ValidationErrors errors)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        if (text.Length > MaxLength)
        {
            errors.Add(field, $"Search text must be at most {MaxLength} characters.");
            return null;
        }

        return text;
    }

    /// <summary>A LIKE pattern matching values that contain <paramref name="text"/> literally.</summary>
    public static string ContainsPattern(string text) =>
        "%" + text.Replace(Escape, Escape + Escape).Replace("%", Escape + "%").Replace("_", Escape + "_") + "%";
}
