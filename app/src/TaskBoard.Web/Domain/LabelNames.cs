using System.Globalization;
using System.Text;

namespace TaskBoard.Web.Domain;

public static class LabelNames
{
    public const string Taken = "This board already has a label with that name.";

    /// <summary>What must be unique on a board, so that two labels never differ by colour or case alone.</summary>
    /// <remarks>Ignores what cannot be seen: invisible characters, extra spaces and how accents are encoded.</remarks>
    public static string Normalize(string name)
    {
        var visible = string.Concat(name.Normalize(NormalizationForm.FormC)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.Format));
        return string.Join(' ', visible.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
    }
}
