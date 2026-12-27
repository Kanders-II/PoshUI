// Copyright (c) 2025 Kanders-II. All rights reserved.
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
using System;
using System.Windows;
using System.Windows.Controls;
using System.IO;
using Launcher.ViewModels;
using System.ComponentModel; // For CancelEventArgs
using Launcher.Services; // Theme change notifications
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace Launcher
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        // P/Invoke for Windows 11 rounded corners
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWCP_ROUND = 2;

        public MainWindow()
        {
            InitializeComponent();
            this.SourceInitialized += MainWindow_SourceInitialized;
            this.Loaded += MainWindow_Loaded;
            this.Closing += MainWindow_Closing;
        }

        private void MainWindow_SourceInitialized(object sender, EventArgs e)
        {
            // Apply Windows 11 native rounded corners
            try
            {
                var hwnd = new WindowInteropHelper(this).Handle;
                int preference = DWMWCP_ROUND;
                DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref preference, sizeof(int));
            }
            catch
            {
                // Silently fail on Windows 10 or if API is unavailable
            }
        }

        // Handler for navigating hyperlinks

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            // Initialize
            
            // Subscribe to theme change events from ViewModel
            if (DataContext is MainWindowViewModel viewModel)
            {
                viewModel.ThemeChanged += ViewModel_ThemeChanged;
                
                // Subscribe to PropertyChanged to control sidebar visibility directly
                viewModel.PropertyChanged += ViewModel_PropertyChanged;
                
                // Initial sync of sidebar visibility (in case property was set before subscription)
                if (viewModel.IsSidebarHidden)
                {
                    SidebarColumn.Width = new GridLength(0);
                    SidebarBorder.Width = 0;
                    SidebarBorder.Visibility = Visibility.Collapsed;
                }
                LoggingService.Info($"[SIDEBAR] Initial sync: IsSidebarHidden={viewModel.IsSidebarHidden}, Column={SidebarColumn.Width}, Width={SidebarBorder.Width}, Visibility={SidebarBorder.Visibility}", component: "MainWindow");
            }
            
            // Sync theme toggle button state on window load
            SyncThemeToggleState();

            // -Look Fluent: the Windows 11 typeface, and Mica behind the window where Windows can draw it. Mica
            // needs the window-colour surfaces transparent, so the palette is applied again once it is on.
            if (Launcher.Controls.CanvasLook.Fluent)
            {
                ApplyFluentChrome();
                Launcher.Controls.CanvasLook.ApplyFont(this);
                bool dark = !Launcher.Controls.CanvasTheme.IsLight;
                if (Launcher.Controls.CanvasLook.ApplyMica(this, dark))
                {
                    this.Background = System.Windows.Media.Brushes.Transparent;
                    if (DataContext is MainWindowViewModel vmFluent) vmFluent.SetBaseTheme(dark);
                    LoggingService.Info("Fluent: Mica on", component: "MainWindow");
                }
            }
        }
        
        private void ViewModel_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MainWindowViewModel.IsSidebarHidden))
            {
                if (DataContext is MainWindowViewModel viewModel)
                {
                    // Directly control sidebar AND column width from code-behind
                    if (viewModel.IsSidebarHidden)
                    {
                        LoggingService.Info($"[SIDEBAR] Hiding sidebar: setting Column and Border Width=0, Visibility=Collapsed", component: "MainWindow");
                        SidebarColumn.Width = new GridLength(0);
                        SidebarBorder.Width = 0;
                        SidebarBorder.Visibility = Visibility.Collapsed;
                    }
                    else
                    {
                        LoggingService.Info($"[SIDEBAR] Showing sidebar: restoring Column=Auto, clearing Border Width, Visibility=Visible", component: "MainWindow");
                        SidebarColumn.Width = GridLength.Auto;
                        SidebarBorder.ClearValue(FrameworkElement.WidthProperty);
                        SidebarBorder.Visibility = Visibility.Visible;
                    }
                    LoggingService.Info($"[SIDEBAR] After: Column={SidebarColumn.Width}, Border Width={SidebarBorder.Width}, Visibility={SidebarBorder.Visibility}", component: "MainWindow");
                }
            }
        }

        // Title bar drag to move window
        private void TitleBar_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                // Double-click to maximize/restore
                MaximizeButton_Click(sender, e);
            }
            else if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed)
            {
                this.DragMove();
            }
        }

        // Minimize button
        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        // Maximize/Restore button
        private void MaximizeButton_Click(object sender, RoutedEventArgs e)
        {
            if (this.WindowState == WindowState.Maximized)
            {
                this.WindowState = WindowState.Normal;
                if (MaximizeIcon != null)
                {
                    MaximizeIcon.Text = "\uE922";  // Maximize icon
                }
            }
            else
            {
                this.WindowState = WindowState.Maximized;
                if (MaximizeIcon != null)
                {
                    MaximizeIcon.Text = "\uE923";  // Restore icon
                }
            }
        }

        // Close button
        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private bool IsDarkThemeActive()
        {
            foreach (var dict in Application.Current.Resources.MergedDictionaries)
            {
                var src = dict.Source;
                if (src != null && src.OriginalString != null && src.OriginalString.EndsWith("/Assets/DarkTheme.xaml", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private void ApplyTheme(string themePath)
        {
            // Remove existing theme dictionaries (light or dark) and add the requested one
            var merged = Application.Current.Resources.MergedDictionaries;
            for (int i = merged.Count - 1; i >= 0; i--)
            {
                var md = merged[i];
                var src = md.Source;
                if (src != null)
                {
                    var s = src.OriginalString ?? string.Empty;
                    if (s.EndsWith("/Assets/Fluent.xaml", StringComparison.OrdinalIgnoreCase) ||
                        s.EndsWith("/Assets/DarkTheme.xaml", StringComparison.OrdinalIgnoreCase))
                    {
                        merged.RemoveAt(i);
                    }
                }
            }

            // Build absolute pack URI to ensure reliable resolution
            var packUri = new Uri($"pack://application:,,,{themePath}", UriKind.Absolute);
            var newDict = new ResourceDictionary { Source = packUri };
            // Insert at the beginning to give it highest precedence
            merged.Insert(0, newDict);

            // Recolour canvas controls already on screen - the toggle path with no custom overrides.
            Launcher.Controls.CanvasTheme.OnThemeApplied(themePath.EndsWith("/Assets/Fluent.xaml", StringComparison.OrdinalIgnoreCase));

            // Notify custom controls to refresh their theme-dependent visuals
            ThemeManager.NotifyThemeChanged();
        }

        private void ThemeToggle_Checked(object sender, RoutedEventArgs e)
        {
            // Switch to dark theme
            var viewModel = DataContext as MainWindowViewModel;
            // The Fluent look keeps its own palette above the base theme: only the view model's path rebuilds it for the
            // new mode (swapping the base dictionary alone left every Fluent colour dark).
            if (viewModel != null && Launcher.Controls.CanvasLook.Fluent) { viewModel.SetBaseTheme(true); return; }
            if (viewModel != null && viewModel.HasCustomThemeOverrides)
            {
                // Use ViewModel to re-apply custom overrides with the dark base theme
                viewModel.ReapplyThemeOverrides(isDarkTheme: true);
            }
            else
            {
                ApplyTheme("/Assets/DarkTheme.xaml");
            }
        }

        private void ThemeToggle_Unchecked(object sender, RoutedEventArgs e)
        {
            // Switch to light theme
            var viewModel = DataContext as MainWindowViewModel;
            if (viewModel != null && Launcher.Controls.CanvasLook.Fluent) { viewModel.SetBaseTheme(false); return; }
            if (viewModel != null && viewModel.HasCustomThemeOverrides)
            {
                // Use ViewModel to re-apply custom overrides with the light base theme
                viewModel.ReapplyThemeOverrides(isDarkTheme: false);
            }
            else
            {
                ApplyTheme("/Assets/Fluent.xaml");
            }
        }

        private void SyncThemeToggleState()
        {
            // Temporarily detach event handlers to prevent recursion
            TitleBarThemeToggle.Checked -= ThemeToggle_Checked;
            TitleBarThemeToggle.Unchecked -= ThemeToggle_Unchecked;
            
            try
            {
                // Set IsChecked to match the currently active theme
                TitleBarThemeToggle.IsChecked = IsDarkThemeActive();
            }
            finally
            {
                // Reattach event handlers
                TitleBarThemeToggle.Checked += ThemeToggle_Checked;
                TitleBarThemeToggle.Unchecked += ThemeToggle_Unchecked;
            }
        }

        private void ViewModel_ThemeChanged(object sender, EventArgs e)
        {
            // Sync the theme toggle button state when theme changes from ViewModel
            SyncThemeToggleState();
            Launcher.Controls.CanvasLook.SyncDarkMode(this, !Launcher.Controls.CanvasTheme.IsLight);
        }

        private void MainWindow_Closing(object sender, CancelEventArgs e)
        {
            var viewModel = DataContext as MainWindowViewModel;
            if (viewModel != null)
            {
                string message;
                if (!viewModel.CanClose(out message))
                {
                    if (!string.IsNullOrEmpty(message))
                    {
                        Views.MessageDialog.ShowWarning(message, "Validation Error", this);
                    }
                    e.Cancel = true;
                    return;
                }
                // Window is really closing — tear down the canvas runspace + live-refresh timers.
                viewModel.ShutdownCanvas();
            }
        }

        /// <summary>
        /// The Fluent look's navigation chrome, at Windows 11's NavigationView sizes: no pane header that repeats the
        /// title bar (a custom -SidebarHeader stays, left-aligned and compact), no divider, the menu button at the top
        /// of the pane, 4px pane padding, a 48px compact rail, and the top bar's items with a short accent pill. The
        /// Classic look keeps its layout: everything here runs only when the look is Fluent, and the pane's row
        /// spacing comes from theme resources the Fluent palette overrides (SidebarStep*).
        /// </summary>
        private void ApplyFluentChrome()
        {
            try
            {
                var vm = DataContext as MainWindowViewModel;
                // The title-bar back button, unless the app opted out (POSHUI_HIDE_BACK=1): a wizard with its own Back
                // button does not want a second one that skips its checks.
                bool hideBack = string.Equals(Environment.GetEnvironmentVariable("POSHUI_HIDE_BACK"), "1", StringComparison.Ordinal);
                TitleBarBackButton.Visibility = hideBack ? Visibility.Collapsed : Visibility.Visible;

                // Pane header: the window title is already in the title bar.
                bool hasIcon = vm != null && (!string.IsNullOrEmpty(vm.SidebarHeaderIconPath) || !string.IsNullOrEmpty(vm.SidebarHeaderIconGlyph));
                string head = vm != null ? vm.SidebarHeaderText : null;
                bool duplicate = string.IsNullOrWhiteSpace(head) || string.Equals(head.Trim(), (Title ?? "").Trim(), StringComparison.OrdinalIgnoreCase) || head == "PoshUI";
                if (!hasIcon && duplicate) SidebarBrandingBorder.Visibility = Visibility.Collapsed;
                else
                {
                    // A compact header row: the brand icon in the same 40px column as the page icons, then the name.
                    // Collapsed, the name goes and the icon stays; with no icon the whole header goes.
                    var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                    if (hasIcon)
                    {
                        var box = new Grid { Width = 40, Height = 36 };
                        if (!string.IsNullOrEmpty(vm.SidebarHeaderIconGlyph))
                        {
                            var glyph = new TextBlock
                            {
                                Text = vm.SidebarHeaderIconGlyph, FontSize = 18,
                                FontFamily = new System.Windows.Media.FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
                                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
                            };
                            glyph.SetResourceReference(TextBlock.ForegroundProperty, "FluentAccentTextBrush");
                            box.Children.Add(glyph);
                        }
                        else
                        {
                            var img = new Image { Width = 24, Height = 24, Stretch = System.Windows.Media.Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                            img.SetBinding(Image.SourceProperty, new System.Windows.Data.Binding("SidebarHeaderIconPath") { Converter = TryFindResource("FilePathToImageSourceConverter") as System.Windows.Data.IValueConverter });
                            box.Children.Add(img);
                        }
                        row.Children.Add(box);
                    }
                    if (!string.IsNullOrWhiteSpace(head))
                    {
                        var nameStyle = new Style(typeof(TextBlock));
                        var hide = new DataTrigger { Binding = new System.Windows.Data.Binding("IsSidebarCollapsed"), Value = true };
                        hide.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed));
                        nameStyle.Triggers.Add(hide);
                        var name = new TextBlock
                        {
                            Text = head, FontSize = 14, FontWeight = FontWeights.SemiBold, Style = nameStyle, MaxWidth = 220,
                            TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center,
                            Margin = new Thickness(hasIcon ? 4 : 12, 0, 8, 0), ToolTip = head
                        };
                        name.SetResourceReference(TextBlock.ForegroundProperty, "SidebarTextBrush");
                        row.Children.Add(name);
                    }
                    SidebarBrandingBorder.Child = row;
                    if (hasIcon) SidebarBrandingBorder.Style = new Style(typeof(Border));   // stays when collapsed
                    SidebarBrandingBorder.Background = System.Windows.Media.Brushes.Transparent;
                    SidebarBrandingBorder.Padding = new Thickness(0, 0, 0, 4);
                    SidebarBrandingBorder.Margin = new Thickness(0);
                    SidebarBrandingBorder.MinHeight = 36;
                }
                SidebarDivider.Visibility = Visibility.Collapsed;

                // Pane and list padding: 4px, expanded or compact (the list had 20,16 and the pane 16,20).
                StepsSection.Style = new Style(typeof(Border)) { Setters = { new Setter(Border.PaddingProperty, new Thickness(0)) } };
                var pane = new Style(typeof(Border), SidebarBorder.Style);
                pane.Setters.Add(new Setter(Border.PaddingProperty, new Thickness(4, 4, 4, 4)));
                var compact = new DataTrigger { Binding = new System.Windows.Data.Binding("IsSidebarCollapsed"), Value = true };
                compact.Setters.Add(new Setter(Border.WidthProperty, 48.0));
                compact.Setters.Add(new Setter(Border.PaddingProperty, new Thickness(4)));
                pane.Triggers.Add(compact);
                SidebarBorder.Style = pane;

                // The menu button stays at the foot of the pane (the user's choice), as a 40x36 icon button lined up
                // with the page icons.
                ToggleSidebarButton.HorizontalAlignment = HorizontalAlignment.Left;
                ToggleSidebarButton.Width = 40; ToggleSidebarButton.Height = 36;
                ToggleSidebarButton.Padding = new Thickness(0);
                ToggleSidebarButton.Margin = new Thickness(0, 4, 0, 0);   // local: the style's collapsed trigger no longer moves it
                var burger = ToggleSidebarButton.Content as TextBlock;
                if (burger != null) { burger.FontSize = 16; burger.FontFamily = new System.Windows.Media.FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"); }

                // Top navigation: WinUI's 48px bar with pill-marked items.
                var topItem = TryFindResource("FluentTopNavItemTemplate") as DataTemplate;
                if (topItem != null) TopNavItems.ItemTemplate = topItem;
                TopNavItems.Margin = new Thickness(0);
                TopNavScroll.Padding = new Thickness(8, 0, 8, 0);
            }
            catch (Exception ex) { LoggingService.Warn("Fluent chrome not applied: " + ex.Message, component: "MainWindow"); }
        }

        private void ToggleSidebarButton_Click(object sender, RoutedEventArgs e)
        {
            var viewModel = DataContext as MainWindowViewModel;
            if (viewModel != null)
            {
                viewModel.IsSidebarCollapsed = !viewModel.IsSidebarCollapsed;

                // Animate sidebar width
                if (viewModel.IsSidebarCollapsed)
                {
                    SidebarColumn.Width = new GridLength(Launcher.Controls.CanvasLook.Fluent ? 48 : 60);
                }
                else
                {
                    SidebarColumn.Width = new GridLength(280);
                }
            }
        }
    }
}