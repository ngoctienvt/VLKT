using System;
using System.Globalization;
using System.Text;

namespace VLKT.Core;

public static class ItemSearch
{
    public static bool Matches(string name, string query) =>
        string.IsNullOrWhiteSpace(query) || Fold(name).Contains(Fold(query.Trim()), StringComparison.Ordinal);

    private static string Fold(string value)
    {
        var result = new StringBuilder(value.Length);
        foreach (char c in value.Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                result.Append(c is 'đ' or 'Đ' ? 'D' : char.ToUpperInvariant(c));
        return result.ToString();
    }
}
