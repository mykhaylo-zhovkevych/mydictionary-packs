using System.Globalization;
using System.Text;

namespace MyDictionary.LanguagePacks;

/// <summary>
/// Turns a word into the key used for sorting and prefix search:
/// lower case, and accents removed from Latin, Greek and Cyrillic letters,
/// so "uber" finds "über" and "еж" finds "ёж".
/// Japanese marks (が, ぱ) are kept, because removing them would change the word.
/// The pack builder and the app must use exactly this function.
/// </summary>
public static class SearchKey
{
    public static string Normalize(string text)
    {
        var decomposed = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            // U+0300..U+036F = "Combining Diacritical Marks" (accents, umlauts, breve...).
            if (c is >= '\u0300' and <= '\u036F')
                continue;
            builder.Append(c);
        }
        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>
    /// Upper bound for a prefix range query: every key that starts with
    /// <paramref name="prefix"/> is &gt;= prefix and &lt; the returned value.
    /// </summary>
    public static string PrefixEnd(string prefix) => prefix + '\uFFFF';
}
