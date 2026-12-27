// Copyright (c) 2025 Kanders-II. All rights reserved.
// Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using Launcher.Services;

namespace Launcher.Controls
{
    /// <summary>The Fluent look (New-PoshUICanvas -Look Fluent): Windows 11's colours, the Windows accent,
    /// Segoe UI Variable, Mica behind the window, and Fluent templates for the canvas controls.
    ///
    /// How it sits on the theme system, so nothing about the Classic look changes:
    ///   * The base theme (DarkTheme.xaml / Fluent.xaml - the latter is the Classic LIGHT palette, despite
    ///     its name) still loads first. The Fluent palette is a dictionary built here, inserted right after
    ///     it, so it replaces the base's brushes and Set-UITheme slot overrides (added last) still win.
    ///   * The Fluent control styles (Assets\FluentLook.xaml) are merged after CanvasStyles.xaml under the same
    ///     keys (CanvasPrimaryButtonStyle, CanvasComboBoxStyle, ...), so every TryFindResource the factory
    ///     already does picks them up. Text boxes, password boxes, check boxes, radio buttons and toggles carry
    ///     no style in the Classic look; CanvasControlFactory gives them the Fluent* styles from here.
    ///   * Every brush the styles use is a DynamicResource, and the palette is rebuilt on each theme apply,
    ///     so the light/dark toggle recolours a Fluent window in place like any other.</summary>
    internal static class CanvasLook
    {
        public static bool Fluent { get; private set; }
        /// <summary>True once Mica is on behind the main window: the window-colour surfaces (frame, title bar,
        /// navigation pane) are then transparent so the backdrop shows through them.</summary>
        public static bool MicaOn { get; private set; }

        private const string PaletteTag = "_PoshUIFluentPalette";
        private const string StylesSource = "/Assets/FluentLook.xaml";
        public const string FontFamilyName = "Segoe UI Variable Text, Segoe UI";

        public static void Set(string look)
        {
            Fluent = string.Equals((look ?? "").Trim(), "Fluent", StringComparison.OrdinalIgnoreCase);
            if (Fluent) LoggingService.Info("Look: Fluent (Windows 11 styles, palette, accent, Mica)", component: "CanvasLook");
        }

        /// <summary>Called by the theme apply, after the base theme is in place and before Set-UITheme's
        /// overrides go on: swaps in the Fluent palette for the mode, and makes sure the Fluent styles are loaded.</summary>
        public static void ApplyResources(IList<ResourceDictionary> merged, bool isDark)
        {
            if (!Fluent) return;
            for (int i = merged.Count - 1; i >= 0; i--)
                if (merged[i].Source == null && merged[i].Contains(PaletteTag)) merged.RemoveAt(i);
            int at = 0;
            for (int i = 0; i < merged.Count; i++)
            {
                var s = merged[i].Source == null ? "" : merged[i].Source.OriginalString ?? "";
                if (s.EndsWith("/Assets/Fluent.xaml", StringComparison.OrdinalIgnoreCase) || s.EndsWith("/Assets/DarkTheme.xaml", StringComparison.OrdinalIgnoreCase)) { at = i + 1; break; }
            }
            merged.Insert(at, BuildPalette(isDark));

            bool hasStyles = false;
            foreach (var d in merged) if (d.Source != null && (d.Source.OriginalString ?? "").EndsWith(StylesSource, StringComparison.OrdinalIgnoreCase)) { hasStyles = true; break; }
            if (!hasStyles)
            {
                // After CanvasStyles.xaml so its keys win; Set-UITheme's overlay is re-added at the end by the caller.
                int styles = merged.Count;
                for (int i = 0; i < merged.Count; i++) if (merged[i].Source == null && merged[i].Contains("_PoshUICustomTheme")) { styles = i; break; }
                try { merged.Insert(styles, new ResourceDictionary { Source = new Uri(StylesSource, UriKind.Relative) }); }
                catch (Exception ex) { LoggingService.Error("Fluent styles failed to load", ex, component: "CanvasLook"); }
            }
        }

        // ── the palette ──────────────────────────────────────────────────────────
        // Windows 11 (WinUI 3) values, flattened to solid colours: WPF on .NET Framework has no layered
        // translucent fills, so each "fill on a surface" is pre-blended onto the surface it sits on.
        private static ResourceDictionary BuildPalette(bool dark)
        {
            var accent = ReadAccent();
            // WinUI: the accent fill is Light2 of the system palette in dark mode and Dark1 in light mode;
            // text on it is black in dark mode and white in light mode.
            Color fill = dark ? accent[1] : accent[4];
            Color fillHover = dark ? Blend(fill, Colors.Black, 0.10) : Blend(fill, Colors.White, 0.10);
            Color fillPressed = dark ? Blend(fill, Colors.Black, 0.20) : Blend(fill, Colors.White, 0.20);
            Color onAccent = dark ? Colors.Black : Colors.White;
            Color accentText = dark ? accent[0] : accent[5];   // accent used as text / links: Light3 or Dark2

            var p = new Dictionary<string, string>
            {
                // surfaces
                { "AppBackgroundBrush", dark ? "#202020" : "#F3F3F3" }, { "BackgroundBrush", dark ? "#202020" : "#F3F3F3" },
                { "ContentBackgroundBrush", dark ? "#272727" : "#F9F9F9" }, { "FluentLayerBrush", dark ? "#272727" : "#F9F9F9" },
                { "FluentLayerStrokeBrush", dark ? "#1C1C1C" : "#E5E5E5" },
                { "CardBackgroundBrush", dark ? "#2B2B2B" : "#FFFFFF" }, { "ChartBackgroundBrush", dark ? "#2B2B2B" : "#FFFFFF" },
                { "WorkflowCardBackgroundBrush", dark ? "#2B2B2B" : "#FFFFFF" }, { "WorkflowCardBorderBrush", dark ? "#1C1C1C" : "#E5E5E5" },
                { "SidebarBackgroundBrush", dark ? "#202020" : "#F3F3F3" }, { "SidebarTextBrush", dark ? "#FFFFFF" : "#1A1A1A" },
                { "TitleBarBackgroundBrush", dark ? "#202020" : "#F3F3F3" }, { "TitleBarTextBrush", dark ? "#FFFFFF" : "#1A1A1A" },
                { "TitleBarBorderBrush", dark ? "#202020" : "#F3F3F3" }, { "TitleBarButtonHoverBrush", dark ? "#2D2D2D" : "#E9E9E9" },
                { "TitleBarButtonPressedBrush", dark ? "#292929" : "#EDEDED" },
                { "DialogTitleBarBrush", dark ? "#202020" : "#F3F3F3" }, { "DialogTitleBarForegroundBrush", dark ? "#FFFFFF" : "#1A1A1A" },
                { "DialogTitleBarHoverBrush", dark ? "#2D2D2D" : "#E9E9E9" },
                // strokes
                { "BorderBrush", dark ? "#1C1C1C" : "#E5E5E5" }, { "BorderLightBrush", dark ? "#383838" : "#EBEBEB" }, { "DividerBrush", dark ? "#383838" : "#E5E5E5" },
                { "FluentCardStrokeBrush", dark ? "#1C1C1C" : "#E5E5E5" }, { "FluentControlStrokeBrush", dark ? "#3A3A3A" : "#E5E5E5" },
                { "FluentControlStrokeBottomBrush", dark ? "#8B8B8B" : "#868686" }, { "FluentDividerBrush", dark ? "#383838" : "#E5E5E5" },
                // controls
                { "FluentControlFillBrush", dark ? "#2D2D2D" : "#FFFFFF" }, { "FluentControlHoverBrush", dark ? "#323232" : "#F9F9F9" },
                { "FluentControlPressedBrush", dark ? "#272727" : "#F5F5F5" }, { "FluentControlDisabledBrush", dark ? "#262626" : "#F5F5F5" },
                { "FluentFieldFocusBrush", dark ? "#1F1F1F" : "#FFFFFF" },
                { "FluentSubtleHoverBrush", dark ? "#323232" : "#EAEAEA" }, { "FluentSubtlePressedBrush", dark ? "#2B2B2B" : "#EDEDED" },
                { "FluentToggleOffStrokeBrush", dark ? "#C5C5C5" : "#5D5D5D" }, { "FluentToggleOffKnobBrush", dark ? "#CFCFCF" : "#5D5D5D" },
                { "FluentFlyoutBrush", dark ? "#2C2C2C" : "#F9F9F9" }, { "FluentFlyoutStrokeBrush", dark ? "#1C1C1C" : "#E0E0E0" },
                { "TextBoxBackgroundBrush", dark ? "#2D2D2D" : "#FFFFFF" }, { "TextBoxDisabledBackgroundBrush", dark ? "#262626" : "#F9F9F9" },
                { "ButtonBackgroundBrush", dark ? "#2D2D2D" : "#FFFFFF" }, { "ButtonForegroundBrush", dark ? "#FFFFFF" : "#1A1A1A" },
                { "ButtonHoverBrush", dark ? "#323232" : "#F9F9F9" }, { "ButtonPressedBrush", dark ? "#272727" : "#F5F5F5" },
                { "ButtonDisabledBrush", dark ? "#262626" : "#F5F5F5" },
                { "IconButtonHoverBrush", dark ? "#0FFFFFFF" : "#0A000000" },   // see-through: it also sits on the Mica pane { "IconButtonCheckedBrush", dark ? "#3A3A3A" : "#E0E0E0" },
                // text
                { "BodyForegroundBrush", dark ? "#FFFFFF" : "#1A1A1A" }, { "ForegroundBrush", dark ? "#FFFFFF" : "#1A1A1A" },
                { "HeadingForegroundBrush", dark ? "#FFFFFF" : "#1A1A1A" }, { "TitleForegroundBrush", dark ? "#FFFFFF" : "#1A1A1A" },
                { "SecondaryForegroundBrush", dark ? "#C5C5C5" : "#5D5D5D" }, { "SecondaryBrush", dark ? "#9A9A9A" : "#8A8A8A" },
                { "DisabledForegroundBrush", dark ? "#787878" : "#A0A0A0" }, { "FluentTertiaryTextBrush", dark ? "#9A9A9A" : "#8A8A8A" },
                // status (WinUI system fill colours)
                { "SuccessBrush", dark ? "#6CCB5F" : "#0F7B0F" }, { "WarningBrush", dark ? "#FCE100" : "#9D5D00" },
                { "ErrorBrush", dark ? "#FF99A4" : "#C42B1C" }, { "InfoBrush", dark ? Hex(accentText) : Hex(accentText) },
                // InfoBar / badge backgrounds (WinUI SystemFillColor*BackgroundBrush, flattened)
                { "FluentSuccessBgBrush", dark ? "#393D1B" : "#DFF6DD" }, { "FluentWarningBgBrush", dark ? "#433519" : "#FFF4CE" },
                { "FluentErrorBgBrush", dark ? "#442726" : "#FDE7E9" }, { "FluentInfoBgBrush", dark ? "#2E2E2E" : "#F6F6F6" },
                { "FluentNeutralBgBrush", dark ? "#3A3A3A" : "#EBEBEB" }, { "FluentSubtleFillBrush", dark ? "#353535" : "#F5F5F5" }, { "FluentChevronBrush", dark ? "#C5C5C5" : "#5D5D5D" },
                { "TaskSuccessAccentBrush", dark ? "#6CCB5F" : "#0F7B0F" }, { "TaskErrorAccentBrush", dark ? "#FF99A4" : "#C42B1C" },
                { "TaskPendingAccentBrush", dark ? "#9A9A9A" : "#8A8A8A" },
                { "TaskAlternateBackgroundBrush", dark ? "#2D2D2D" : "#F9F9F9" }, { "TaskHoverBackgroundBrush", dark ? "#323232" : "#F5F5F5" },
                { "ProgressBackgroundBrush", dark ? "#3A3A3A" : "#E0E0E0" }, { "TimelineConnectorBrush", dark ? "#3A3A3A" : "#E0E0E0" },
                { "TimelineCircleBackgroundBrush", dark ? "#2B2B2B" : "#FFFFFF" },
                { "OutputLogBackgroundBrush", dark ? "#1F1F1F" : "#F9F9F9" }, { "OutputLogBorderBrush", dark ? "#383838" : "#E5E5E5" },
                { "OutputLogTextBrush", dark ? "#E0E0E0" : "#1A1A1A" },
            };
            // Text fields, password fields and drop-downs draw from their own keys, so a theme can give inputs a
            // different surface from buttons and page text (white fields on a dark page, say). By default they are
            // exactly the shared control colours, so nothing changes unless a theme sets them.
            p["FluentInputFillBrush"] = p["FluentControlFillBrush"];
            p["FluentInputHoverBrush"] = p["FluentControlHoverBrush"];
            p["FluentInputFocusBrush"] = p["FluentFieldFocusBrush"];
            p["FluentInputStrokeBrush"] = p["FluentControlStrokeBrush"];
            p["FluentInputForegroundBrush"] = p["BodyForegroundBrush"];
            p["FluentInputPlaceholderBrush"] = p["SecondaryForegroundBrush"];
            // the accent everywhere the engine names one
            foreach (var k in new[] { "PrimaryBrush", "AccentBrush", "SystemAccentColorBrush", "ProgressForegroundBrush",
                                      "TaskActiveAccentBrush", "TextBoxFocusBorderBrush", "FluentAccentBrush" })
                p[k] = Hex(fill);
            p["PrimaryLightBrush"] = Hex(dark ? accent[0] : accent[3]);
            p["PrimaryDarkBrush"] = Hex(dark ? accent[3] : accent[5]);
            p["PrimaryDarkerBrush"] = Hex(dark ? accent[4] : accent[6]);
            p["FluentAccentHoverBrush"] = Hex(fillHover);
            p["FluentAccentPressedBrush"] = Hex(fillPressed);
            p["FluentOnAccentBrush"] = Hex(onAccent);
            p["NavBadgeForegroundBrush"] = Hex(onAccent);
            p["FluentAccentTextBrush"] = Hex(accentText);
            // The navigation pane (MainWindow.xaml): the current page is plain text on a subtle fill with the
            // accent pill beside it, not accent-coloured text.
            p["SidebarHighlightBrush"] = dark ? "#FFFFFF" : "#1A1A1A";
            // See-through (WinUI SubtleFillColorSecondary), so they sit on Mica instead of showing as grey slabs; the hover is
            // the same shape as the current row (MainWindow.xaml), and the Classic whole-step hover is switched off.
            p["SidebarCurrentBackgroundBrush"] = dark ? "#0FFFFFFF" : "#0A000000";
            p["SidebarRowHoverBrush"] = dark ? "#0BFFFFFF" : "#07000000";
            p["SidebarStepHoverBrush"] = "#00000000";
            p["SidebarCurrentPillBrush"] = Hex(fill);

            if (MicaOn)
                foreach (var k in new[] { "AppBackgroundBrush", "BackgroundBrush", "SidebarBackgroundBrush", "TitleBarBackgroundBrush", "TitleBarBorderBrush" })
                    p[k] = "#00000000";

            var d = new ResourceDictionary();
            d[PaletteTag] = true;
            foreach (var kv in p) d[kv.Key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(kv.Value));
            // the Color keys some base styles read with StaticResource-like lookups
            d["BackgroundColor"] = (Color)ColorConverter.ConvertFromString(dark ? "#202020" : "#F3F3F3");
            d["ForegroundColor"] = (Color)ColorConverter.ConvertFromString(p["BodyForegroundBrush"]);
            d["BorderColor"] = (Color)ColorConverter.ConvertFromString(p["BorderBrush"]);
            d["AccentColor"] = fill; d["PrimaryColor"] = fill;
            d["PrimaryLightColor"] = (Color)ColorConverter.ConvertFromString(p["PrimaryLightBrush"]);
            d["PrimaryDarkColor"] = (Color)ColorConverter.ConvertFromString(p["PrimaryDarkBrush"]);
            d["PrimaryDarkerColor"] = (Color)ColorConverter.ConvertFromString(p["PrimaryDarkerBrush"]);
            d["SidebarCurrentFontWeight"] = FontWeights.Normal;
            // The navigation pane at Windows 11's density: 36px rows 4px apart, the icon centred in a 40px cell (so it sits
            // centred in the 48px compact rail too), the label 12px after it.
            d["SidebarStepRowMargin"] = new Thickness(0, 2, 0, 2);
            d["SidebarStepIconMargin"] = new Thickness(6, 2, 0, 2);
            d["SidebarStepTextPadding"] = new Thickness(8, 8, 12, 8);
            d["FluentFontFamily"] = new FontFamily(FontFamilyName);
            d["FluentDisplayFontFamily"] = new FontFamily("Segoe UI Variable Display, Segoe UI");
            return d;
        }

        /// <summary>The Windows accent palette: Light3, Light2, Light1, Accent, Dark1, Dark2, Dark3. From
        /// HKCU\...\Explorer\Accent\AccentPalette (eight RGBA entries); Windows' default blue when it is not there.</summary>
        private static Color[] ReadAccent()
        {
            var def = new[] { "#99EBFF", "#60CDFF", "#0091F8", "#0078D4", "#005FB8", "#004A83", "#003D6B" };
            var c = new Color[7];
            for (int i = 0; i < 7; i++) c[i] = (Color)ColorConverter.ConvertFromString(def[i]);
            if (string.Equals(Environment.GetEnvironmentVariable("POSHUI_FLUENT_ACCENT"), "default", StringComparison.OrdinalIgnoreCase)) return c;
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent"))
                {
                    var bytes = key == null ? null : key.GetValue("AccentPalette") as byte[];
                    if (bytes != null && bytes.Length >= 28)
                        for (int i = 0; i < 7; i++) c[i] = Color.FromRgb(bytes[i * 4], bytes[i * 4 + 1], bytes[i * 4 + 2]);
                }
            }
            catch (Exception ex) { LoggingService.Warn("Could not read the Windows accent colour: " + ex.Message, component: "CanvasLook"); }
            return c;
        }

        private static Color Blend(Color a, Color b, double t)
        {
            return Color.FromRgb((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
        }
        private static string Hex(Color c) { return string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B); }

        // ── the window ───────────────────────────────────────────────────────────
        [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
        [DllImport("dwmapi.dll")] private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref Margins m);
        [StructLayout(LayoutKind.Sequential)] private struct Margins { public int Left, Right, Top, Bottom; }
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;   // Windows 11 22H2 (build 22621) and later
        private const int DWMSBT_MAINWINDOW = 2;             // Mica

        /// <summary>Keeps the Mica tint (and the caption buttons) dark or light with the theme.</summary>
        public static void SyncDarkMode(Window w, bool isDark)
        {
            if (!MicaOn || w == null) return;
            try { var hwnd = new WindowInteropHelper(w).Handle; int dark = isDark ? 1 : 0; DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int)); } catch { }
        }

        /// <summary>The Windows 11 typeface for the whole window.</summary>
        public static void ApplyFont(Window w)
        {
            if (!Fluent || w == null) return;
            try { w.FontFamily = new FontFamily(FontFamilyName); } catch { }
        }

        /// <summary>Mica behind the window, where Windows can draw it (Windows 11 22H2 or later) and it is not
        /// turned off (POSHUI_FLUENT_MICA=0). The window's own background is cleared so the backdrop shows
        /// through the areas painted with the window colour; the layer the pages sit on stays opaque, as in
        /// WinUI. Returns whether Mica is on, so the caller can make the window chrome transparent.</summary>
        public static bool ApplyMica(Window w, bool isDark)
        {
            if (!Fluent || w == null) return false;
            if (Environment.GetEnvironmentVariable("POSHUI_FLUENT_MICA") == "0") return false;
            if (Environment.OSVersion.Version.Build < 22621) return false;
            try
            {
                var hwnd = new WindowInteropHelper(w).Handle;
                if (hwnd == IntPtr.Zero) return false;
                var src = HwndSource.FromHwnd(hwnd);
                if (src == null || src.CompositionTarget == null) return false;
                if (RenderCapability.Tier >> 16 < 2) return false;   // software rendering cannot show it
                int dark = isDark ? 1 : 0;
                DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
                var m = new Margins { Left = -1, Right = -1, Top = -1, Bottom = -1 };
                DwmExtendFrameIntoClientArea(hwnd, ref m);
                int mica = DWMSBT_MAINWINDOW;
                if (DwmSetWindowAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, ref mica, sizeof(int)) != 0) return false;
                src.CompositionTarget.BackgroundColor = Colors.Transparent;
                MicaOn = true;
                return true;
            }
            catch (Exception ex) { LoggingService.Warn("Mica not applied: " + ex.Message, component: "CanvasLook"); return false; }
        }
    }
}
