
using System.Windows;
using System.Windows.Media;

namespace LocalAIHub.Services;

public class ThemeService
{
    private readonly Dictionary<string, string> _darkTheme = new()
    {
        ["BackgroundBrush"] = "#160F14",
        ["SidebarBrush"] = "#1D1219",
        ["CardBrush"] = "#281821",
        ["BorderBrush"] = "#3D2632",

        ["AccentBrush"] = "#D92F68",
        ["AccentHoverBrush"] = "#F04F87",
        ["AccentLightBrush"] = "#FFB6CC",

        ["MutedBrush"] = "#B99AA8",
        ["TextBrush"] = "#F8EAF0",

        ["SurfaceBrush"] = "#222634",
        ["SurfaceBorderBrush"] = "#34394B",
        ["InputBrush"] = "#1D1219",
        ["SecondaryTextBrush"] = "#A6A8B8",
        ["StatusAccentBrush"] = "#B8A8FF",
        ["SuccessBrush"] = "#54B8A0",
        ["WarningBrush"] = "#E5AE54",
        ["DangerBrush"] = "#FF8797"
    };

    private readonly Dictionary<string, string> _lightTheme = new()
    {
        ["BackgroundBrush"] = "#FFF5F8",
        ["SidebarBrush"] = "#FCEAF1",
        ["CardBrush"] = "#FFFFFF",
        ["BorderBrush"] = "#F0C9D8",

        ["AccentBrush"] = "#D92F68",
        ["AccentHoverBrush"] = "#E84A91",
        ["AccentLightBrush"] = "#FAD1E1",

        ["MutedBrush"] = "#9A6078",
        ["TextBrush"] = "#4A1830",

        ["SurfaceBrush"] = "#FFF0F5",
        ["SurfaceBorderBrush"] = "#F1D5E0",
        ["InputBrush"] = "#FFFFFF",
        ["SecondaryTextBrush"] = "#8B6072",
        ["StatusAccentBrush"] = "#9A4CC2",
        ["SuccessBrush"] = "#238A70",
        ["WarningBrush"] = "#A86B12",
        ["DangerBrush"] = "#C43F5B"
    };

    
public void Apply(Window window, string theme)
{
    bool isLight = string.Equals(
        theme,
        "Light",
        StringComparison.OrdinalIgnoreCase
    );

    Dictionary<string, string> palette =
        isLight ? _lightTheme : _darkTheme;

    foreach (var color in palette)
    {
        Color newColor = (Color)ColorConverter.ConvertFromString(
            color.Value
        )!;

        if (window.Resources[color.Key] is SolidColorBrush brush &&
            !brush.IsFrozen)
        {
            // Modificar el pincel existente.
            brush.Color = newColor;
        }
        else
        {
            window.Resources[color.Key] =
                new SolidColorBrush(newColor);
        }
    }

    window.Background = new SolidColorBrush(
        (Color)ColorConverter.ConvertFromString(
            palette["BackgroundBrush"]
        )!
    );

    window.Foreground = new SolidColorBrush(
        (Color)ColorConverter.ConvertFromString(
            palette["TextBrush"]
        )!
    );
}

}
