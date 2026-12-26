using System.Windows;
using System.Windows.Media;

namespace WindowPilot.App.Themes;

public static class ThemeManager
{
    private static readonly IReadOnlyDictionary<string, Color> DarkColors = new Dictionary<string, Color>
    {
        ["WindowBackgroundBrush"] = Color.FromRgb(11, 15, 20),
        ["SidebarBrush"] = Color.FromRgb(16, 22, 31),
        ["SurfaceBrush"] = Color.FromRgb(18, 25, 35),
        ["SurfaceAltBrush"] = Color.FromRgb(24, 34, 48),
        ["BorderBrush"] = Color.FromRgb(41, 53, 69),
        ["TextBrush"] = Color.FromRgb(245, 247, 250),
        ["MutedTextBrush"] = Color.FromRgb(165, 176, 189),
        ["AccentBrush"] = Color.FromRgb(104, 213, 255),
        ["AccentStrongBrush"] = Color.FromRgb(31, 182, 234),
        ["AccentSoftBrush"] = Color.FromRgb(19, 58, 75),
        ["SuccessBrush"] = Color.FromRgb(103, 216, 156),
        ["WarningBrush"] = Color.FromRgb(255, 202, 116),
        ["ErrorBrush"] = Color.FromRgb(255, 132, 132),
        ["OnAccentBrush"] = Color.FromRgb(5, 16, 24),
        ["OverlayBrush"] = Color.FromArgb(204, 11, 15, 20)
    };

    private static readonly IReadOnlyDictionary<string, Color> LightColors = new Dictionary<string, Color>
    {
        ["WindowBackgroundBrush"] = Color.FromRgb(246, 248, 251),
        ["SidebarBrush"] = Color.FromRgb(240, 244, 248),
        ["SurfaceBrush"] = Color.FromRgb(255, 255, 255),
        ["SurfaceAltBrush"] = Color.FromRgb(238, 243, 248),
        ["BorderBrush"] = Color.FromRgb(214, 222, 232),
        ["TextBrush"] = Color.FromRgb(23, 32, 43),
        ["MutedTextBrush"] = Color.FromRgb(92, 104, 118),
        ["AccentBrush"] = Color.FromRgb(0, 120, 212),
        ["AccentStrongBrush"] = Color.FromRgb(0, 90, 158),
        ["AccentSoftBrush"] = Color.FromRgb(217, 240, 255),
        ["SuccessBrush"] = Color.FromRgb(16, 124, 65),
        ["WarningBrush"] = Color.FromRgb(138, 94, 0),
        ["ErrorBrush"] = Color.FromRgb(196, 43, 28),
        ["OnAccentBrush"] = Colors.White,
        ["OverlayBrush"] = Color.FromArgb(204, 246, 248, 251)
    };

    public static void Apply(bool dark)
    {
        if (Application.Current is null)
        {
            return;
        }

        var palette = dark ? DarkColors : LightColors;
        foreach (var item in palette)
        {
            Application.Current.Resources[item.Key] = new SolidColorBrush(item.Value);
        }
    }
}


