// Measures the WCAG 2.1 contrast ratio of every text and fill role in
// ThemeManager against every surface it is painted on, for all eight
// palettes. Exit code 1 means at least one pair fell under AA (4.5:1).
//
//   dotnet run --project tools/contrastcheck
//
// The palette file is compiled in directly, so the numbers describe the
// colours the application ships, not a copy.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using Dosyaktar;

static class Program
{
    static double Channel(double c)
    {
        c /= 255.0;
        return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
    }

    static double Luminance(Color c) => 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);

    static double Ratio(Color a, Color b)
    {
        double la = Luminance(a), lb = Luminance(b);
        if (la < lb) (la, lb) = (lb, la);
        return (la + 0.05) / (lb + 0.05);
    }

    [STAThread]
    static int Main()
    {
        var build = typeof(ThemeManager).GetMethod("Build", BindingFlags.NonPublic | BindingFlags.Static)
                    ?? throw new InvalidOperationException("ThemeManager.Build not found");

        string[] surfaces = { "BackgroundBrush", "SurfaceBrush", "Surface2Brush", "Surface3Brush" };
        string[] textRoles = { "TextPrimaryBrush", "TextSecBrush", "TextMutedBrush", "AccentInkBrush", "SuccessInkBrush", "DangerInkBrush", "WarningInkBrush" };
        string[] fillRoles = { "AccentFillBrush", "Accent2FillBrush", "DangerFillBrush", "SuccessFillBrush", "WarningFillBrush" };

        int failures = 0;
        double lowest = 21;

        foreach (var palette in ThemeManager.Palettes)
        {
            var dict = (ResourceDictionary)build.Invoke(null, new object[] { palette })!;
            Color ColorOf(string key) => ((SolidColorBrush)dict[key]).Color;

            double themeLow = 21;
            string themeLowAt = "";
            var problems = new List<string>();

            foreach (var role in textRoles)
            {
                var ink = ColorOf(role);
                foreach (var surface in surfaces)
                {
                    double r = Ratio(ink, ColorOf(surface));
                    if (r < themeLow) { themeLow = r; themeLowAt = role + " on " + surface; }
                    if (r < 4.5) { failures++; problems.Add($"{role} on {surface}: {r:F2}"); }
                }
            }

            foreach (var role in fillRoles)
            {
                double r = Ratio(ColorOf(role), Colors.White);
                if (r < themeLow) { themeLow = r; themeLowAt = role + " under white text"; }
                if (r < 4.5) { failures++; problems.Add($"{role} under white text: {r:F2}"); }
            }

            lowest = Math.Min(lowest, themeLow);
            Console.WriteLine($"{(palette.IsDark ? "dark " : "light")}  {palette.Name,-9}  lowest {themeLow:F2}  ({themeLowAt})");
            foreach (var p in problems) Console.WriteLine($"        under AA — {p}");
        }

        Console.WriteLine();
        if (failures == 0)
        {
            Console.WriteLine($"PASS  {ThemeManager.Palettes.Count} palettes, lowest ratio {lowest:F2}, AA needs 4.50");
            return 0;
        }

        Console.WriteLine($"FAIL  {failures} pairs under AA");
        return 1;
    }
}
