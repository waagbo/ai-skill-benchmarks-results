using System.Globalization;
using System.Text;

namespace DataTable.Demo;

/// <summary>
/// The one rule for comparing text, the same as in the component (text.ts). No locale-aware
/// comparison: the results compare by character code (ordinal).
/// </summary>
public static class TextRule
{
    /// <summary>For search and filters: no case, but accents count.</summary>
    public static string Lower(string text) => text.Replace('İ', 'i').ToLowerInvariant();

    /// <summary>For sorting: no case, no accents, and ø as o.</summary>
    public static string SortKey(string text)
    {
        var key = new StringBuilder(text.Length);
        foreach (var rune in Lower(text).EnumerateRunes())
        {
            // Rune by rune, because Normalize rejects a whole string with one noncharacter in it.
            var parts = IsNoncharacter(rune.Value) ? rune.ToString() : rune.ToString().Normalize(NormalizationForm.FormD);
            foreach (var part in parts.EnumerateRunes())
            {
                if (Rune.GetUnicodeCategory(part) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark) continue;
                key.Append(part.Value == 'ø' ? "o" : part.ToString());
            }
        }
        return key.ToString();
    }

    private static bool IsNoncharacter(int value) => (value & 0xFFFE) == 0xFFFE || value is >= 0xFDD0 and <= 0xFDEF;
}
