using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace SparkForge.App.Services;

public static class AppThemeService
{
    public static IReadOnlyList<string> Choices { get; } = new global::_003C_003Ez__ReadOnlyArray<string>(new string[3] { "System", "Light", "Dark" });

    public static string Apply(string? requestedTheme)
    {
        string text = Choices.FirstOrDefault((string item) => item.Equals(requestedTheme, StringComparison.OrdinalIgnoreCase)) ?? "System";
        string text2 = ((text == "System") ? ReadSystemTheme() : text);
        if (Application.Current == null)
        {
            return text2;
        }
        foreach (var (key, color2) in GetPalette(text2))
        {
            Application.Current.Resources[key] = new SolidColorBrush(color2);
        }
        ResourceDictionary resources = Application.Current.Resources;
        resources[SystemColors.WindowBrushKey] = resources["SparkInputBrush"];
        resources[SystemColors.ControlBrushKey] = resources["SparkControlBrush"];
        resources[SystemColors.WindowTextBrushKey] = resources["SparkInputTextBrush"];
        resources[SystemColors.ControlTextBrushKey] = resources["SparkTextBrush"];
        resources[SystemColors.HighlightBrushKey] = resources["SparkSelectionBrush"];
        resources[SystemColors.HighlightTextBrushKey] = resources["SparkSelectionTextBrush"];
        resources[SystemColors.GrayTextBrushKey] = resources["SparkDisabledTextBrush"];
        return text2;
    }

    public static IReadOnlyDictionary<string, Color> GetPalette(string effectiveTheme)
    {
        return (effectiveTheme.Equals("Dark", StringComparison.OrdinalIgnoreCase) ? new Dictionary<string, string>
        {
            ["SparkAccentBrush"] = "#A8B6FF",
            ["SparkTextBrush"] = "#F4F6FC",
            ["SparkHeaderBrush"] = "#151B2D",
            ["SparkBackgroundBrush"] = "#171B26",
            ["SparkSurfaceBrush"] = "#222838",
            ["SparkSubtleBrush"] = "#2D3548",
            ["SparkControlBrush"] = "#282F41",
            ["SparkBorderBrush"] = "#566078",
            ["SparkMutedBrush"] = "#B7C0D5",
            ["SparkWarningBrush"] = "#FFD074",
            ["SparkDangerBrush"] = "#FF8B8B",
            ["SparkSelectionBrush"] = "#43579D",
            ["SparkSelectionTextBrush"] = "#FFFFFF",
            ["SparkDisabledTextBrush"] = "#A8B0C3",
            ["SparkInputBrush"] = "#171E2D",
            ["SparkInputTextBrush"] = "#F4F6FC",
            ["SparkDisabledInputBrush"] = "#30384B"
        } : new Dictionary<string, string>
        {
            ["SparkAccentBrush"] = "#4056C7",
            ["SparkTextBrush"] = "#151923",
            ["SparkHeaderBrush"] = "#202844",
            ["SparkBackgroundBrush"] = "#F5F6FA",
            ["SparkSurfaceBrush"] = "#FFFFFF",
            ["SparkSubtleBrush"] = "#E9ECF4",
            ["SparkControlBrush"] = "#FFFFFF",
            ["SparkBorderBrush"] = "#C7CDDA",
            ["SparkMutedBrush"] = "#555D70",
            ["SparkWarningBrush"] = "#8A5700",
            ["SparkDangerBrush"] = "#A22D2D",
            ["SparkSelectionBrush"] = "#DCE4FF",
            ["SparkSelectionTextBrush"] = "#111827",
            ["SparkDisabledTextBrush"] = "#6E7687",
            ["SparkInputBrush"] = "#FFFFFF",
            ["SparkInputTextBrush"] = "#151923",
            ["SparkDisabledInputBrush"] = "#E1E4EA"
        }).ToDictionary<KeyValuePair<string, string>, string, Color>((KeyValuePair<string, string> item) => item.Key, (KeyValuePair<string, string> item) => (Color)ColorConverter.ConvertFromString(item.Value), StringComparer.Ordinal);
    }

    private static string ReadSystemTheme()
    {
        if (!OperatingSystem.IsWindows())
        {
            return "Light";
        }
        try
        {
            using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize");
            object obj = registryKey?.GetValue("AppsUseLightTheme");
            return (obj is int && (int)obj == 0) ? "Dark" : "Light";
        }
        catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
        {
            return "Light";
        }
    }
}
