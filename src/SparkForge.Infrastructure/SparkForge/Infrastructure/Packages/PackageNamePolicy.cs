using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Text.RegularExpressions.Generated;
using SparkForge.Core.Packages;

namespace SparkForge.Infrastructure.Packages;

public sealed class PackageNamePolicy : IPackageNamePolicy
{
    private const int MaximumComponentLength = 80;

    private static readonly HashSet<string> ReservedNames = BuildReservedNames();

    public PackageNameEvaluation Evaluate(string packageName, string? jsonFilenameOverride = null)
    {
        if (packageName == null)
        {
            packageName = string.Empty;
        }
        List<string> list = new List<string>();
        List<string> list2 = new List<string>();
        string text = SanitizeComponent(packageName, list);
        if (string.IsNullOrWhiteSpace(packageName))
        {
            list2.Add("Package name cannot be empty or whitespace only.");
        }
        string text2 = packageName.Trim();
        if ((text2 == "." || text2 == "..") ? true : false)
        {
            list2.Add("Package name cannot be '.' or '..'.");
        }
        if (string.IsNullOrWhiteSpace(text))
        {
            list2.Add("Package name contains no usable filename characters.");
        }
        if (ReservedNames.Contains(text))
        {
            text += "_Package";
            list.Add("The reserved Windows device name was suffixed with '_Package'.");
        }
        if (text.Length > 80)
        {
            text = text.Substring(0, 80).TrimEnd(new char[2] { ' ', '.' });
            list.Add($"Package name was shortened to {80} characters.");
        }
        string text3 = (string.IsNullOrWhiteSpace(jsonFilenameOverride) ? text : jsonFilenameOverride.Trim());
        while (text3.EndsWith(".json.json", StringComparison.OrdinalIgnoreCase))
        {
            text2 = text3;
            text3 = text2.Substring(0, text2.Length - 5);
            list.Add("The accidental double .json extension was collapsed.");
        }
        if (text3.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
        {
            text2 = text3;
            text3 = text2.Substring(0, text2.Length - 5);
        }
        string text4 = SanitizeComponent(text3, list);
        if (ReservedNames.Contains(text4))
        {
            text4 += "_Document";
            list.Add("The reserved JSON filename was suffixed with '_Document'.");
        }
        if (text4.Length > 80)
        {
            text4 = text4.Substring(0, 80).TrimEnd(new char[2] { ' ', '.' });
            list.Add($"JSON filename was shortened to {80} characters.");
        }
        if (string.IsNullOrWhiteSpace(text4))
        {
            list2.Add("JSON filename contains no usable filename characters.");
        }
        else if (string.Equals(text4, "mod", StringComparison.OrdinalIgnoreCase))
        {
            list2.Add("The starter ZeroSpark document cannot be named mod.json.");
        }
        string text5 = (string.IsNullOrWhiteSpace(text4) ? ".json" : (text4 + ".json"));
        bool wasSanitized = !string.Equals(packageName, text, StringComparison.Ordinal) || (!string.IsNullOrWhiteSpace(jsonFilenameOverride) && !string.Equals(jsonFilenameOverride, text5, StringComparison.Ordinal));
        return new PackageNameEvaluation(packageName, text, text5, wasSanitized, list2.Count == 0, list.Distinct<string>(StringComparer.Ordinal).ToArray(), list2.Distinct<string>(StringComparer.Ordinal).ToArray());
    }

    private static string SanitizeComponent(string value, List<string> warnings)
    {
        string text = value.Trim();
        if (!string.Equals(value, text, StringComparison.Ordinal))
        {
            warnings.Add("Leading or trailing whitespace was removed.");
        }
        StringBuilder stringBuilder = new StringBuilder(text.Length);
        bool flag = false;
        string text2 = text;
        foreach (char c in text2)
        {
            bool flag2 = c < ' ';
            if (!flag2)
            {
                bool flag3;
                switch (c)
                {
                    case '"':
                    case '*':
                    case '/':
                    case ':':
                    case '<':
                    case '>':
                    case '?':
                    case '\\':
                    case '|':
                        flag3 = true;
                        break;
                    default:
                        flag3 = false;
                        break;
                }
                flag2 = flag3;
            }
            if (flag2)
            {
                stringBuilder.Append('-');
                flag = true;
            }
            else
            {
                stringBuilder.Append(c);
            }
        }
        if (flag)
        {
            warnings.Add("Invalid Windows filename characters were replaced with '-'.");
        }
        string text3 = DuplicateSeparatorRegex().Replace(stringBuilder.ToString(), "-").Trim();
        if (!string.Equals(text3, stringBuilder.ToString(), StringComparison.Ordinal))
        {
            warnings.Add("Duplicate separators were collapsed.");
        }
        string text4 = text3.TrimEnd(new char[2] { ' ', '.' });
        if (!string.Equals(text3, text4, StringComparison.Ordinal))
        {
            warnings.Add("Trailing spaces or periods were removed.");
        }
        return text4;
    }

    private static HashSet<string> BuildReservedNames()
    {
        HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "CON", "PRN", "AUX", "NUL" };
        for (int i = 1; i <= 9; i++)
        {
            hashSet.Add($"COM{i}");
            hashSet.Add($"LPT{i}");
        }
        return hashSet;
    }

    [GeneratedCode("System.Text.RegularExpressions.Generator", "10.0.14.32716")]
    private static Regex DuplicateSeparatorRegex()
    {
        return _003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__DuplicateSeparatorRegex_1.Instance;
    }
}
