// Copyright (c) 2025 Kanders-II. All rights reserved.
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Launcher.Controls;
using Launcher.Services;
using System.Management.Automation;
using System.Management.Automation.Runspaces;
using System.Security; // Needed for SecureString checks and SecurityException
using System.Text;
using System.Text.RegularExpressions;
using System.Runtime.CompilerServices;
using Microsoft.Win32;
using System.Windows.Threading;
using Win32 = Microsoft.Win32;
using System.Management.Automation.Language; // Required for Parser and AST nodes
using System.Collections.Specialized;
using System.Runtime.InteropServices;

namespace Launcher.ViewModels
{
    public class MainWindowViewModel : INotifyPropertyChanged
    {
        private int _currentStep = 1;
        private string _windowTitle = "PoshUI";
        private object _currentPage;
        private string _scriptPath;
        private string _definitionFile;   // the definition file when one was read; null for an in-process definition
        private Launcher.Controls.CanvasBridge _canvasBridge;   // shared in-proc runtime for Canvas pages
        private bool _canvasProgrammaticClose;                  // set by Submit-UICanvas to skip the close prompt
        private bool _canvasNoBack;                             // Lock-UICanvasNavigation: block backward page nav
        private readonly IDialogService _dialogService;
        private List<WizardStep> _wizardSteps = new List<WizardStep>();

        private ScriptData _parsedData;
        private int _currentPageIndex = -1;

        // Branding fields
        private string _windowTitleIconPath;
        private string _sidebarHeaderText = "PoshUI";
        private string _sidebarHeaderIconPath;
        private string _sidebarHeaderIconGlyph;
        private string _sidebarHeaderIconOrientation = "Left";

        private string _scriptHash;
        private DateTime? _scriptLoadTime;
        
        // Theme override storage for toggle support
        private Dictionary<string, string> _themeOverridesSingle; // Single-mode: same overrides for both themes
        private Dictionary<string, string> _themeOverridesLight;  // Dual-mode: light-specific overrides
        private Dictionary<string, string> _themeOverridesDark;   // Dual-mode: dark-specific overrides
        private bool _hasDualThemeOverrides; // True when Light/Dark overrides are provided
        
        // Progress indicator fields
        private bool _isProcessing = false;
        private string _processingMessage = "Loading...";

        public event PropertyChangedEventHandler PropertyChanged;

        // Event to notify UI of theme changes for toggle synchronization
        public event EventHandler ThemeChanged;

        // Global animation toggle - static so it can be accessed from XAML converters and code-behind
        public static bool AnimationsEnabled { get; set; } = true;

        /// <summary>
        /// Instance property wrapping the static AnimationsEnabled for XAML binding.
        /// </summary>
        public bool IsAnimationsEnabled
        {
            get { return AnimationsEnabled; }
            set
            {
                AnimationsEnabled = value;
                OnPropertyChanged(nameof(IsAnimationsEnabled));
            }
        }

        public ObservableCollection<StepItem> Steps { get; private set; }
        
        // Cache for page ViewModels to prevent recreation on navigation
        private Dictionary<int, object> _pageCache = new Dictionary<int, object>();
        
        public readonly ICommand LoadScriptCommand;

        public int CurrentStep
        {
            get => _currentStep;
            set
            {
                if (_currentStep == value || Steps == null) return;

                int previousStep = _currentStep;
                _currentStep = value;
                // The Back button's history: every page left, except when Back itself is what moved.
                if (!_goingBack && previousStep >= 1)
                {
                    _pageHistory.Add(previousStep);
                    if (_pageHistory.Count > 100) _pageHistory.RemoveAt(0);
                    OnPropertyChanged(nameof(CanGoBack));
                }
                OnPropertyChanged(nameof(CurrentStep));

                _currentPageIndex = _currentStep - 1;
                LoggingService.Trace($"CurrentStep set to {_currentStep}, _currentPageIndex updated to {_currentPageIndex}", component: "MainWindowViewModel");

                UpdateStepCurrentState(previousStep, _currentStep);

                if (_wizardSteps.Any())
                {
                    UpdateCurrentPage();
                }

            }
        }

        // ── Back (the Fluent look's title-bar button, Show-UICanvasPage -Back) ─────────────────────────────────
        private readonly List<int> _pageHistory = new List<int>();
        private bool _goingBack;
        public bool CanGoBack { get { return _pageHistory.Count > 0 && !_canvasNoBack; } }
        private ICommand _goBackCommand;
        public ICommand GoBackCommand { get { return _goBackCommand ?? (_goBackCommand = new RelayCommand(_ => GoBack())); } }

        /// <summary>Shows the page that was on screen before this one. False when there is none (or navigation is
        /// locked): nothing moves.</summary>
        public bool GoBack()
        {
            if (_canvasNoBack || Steps == null) return false;
            while (_pageHistory.Count > 0)
            {
                int step = _pageHistory[_pageHistory.Count - 1];
                _pageHistory.RemoveAt(_pageHistory.Count - 1);
                if (step < 1 || step > Steps.Count || step == _currentStep) continue;
                _goingBack = true;
                try { CurrentStep = step; } finally { _goingBack = false; }
                OnPropertyChanged(nameof(CanGoBack));
                return true;
            }
            OnPropertyChanged(nameof(CanGoBack));
            return false;
        }

        /// <summary>Set-UICanvasPageBadge: a short text on a page's navigation item; empty clears it.</summary>
        public void SetPageBadge(string page, string text, string kind)
        {
            if (Steps == null || string.IsNullOrWhiteSpace(page)) return;
            StepItem item = null;
            foreach (var s in Steps) if (s != null && string.Equals(s.Title, page.Trim(), StringComparison.OrdinalIgnoreCase)) { item = s; break; }
            if (item == null) { LoggingService.Warn("Set-UICanvasPageBadge: no page titled '" + page + "'.", component: "MainWindowViewModel"); return; }
            item.BadgeKind = (kind ?? "").Trim().ToLowerInvariant();
            item.Badge = text ?? "";
        }

        // ── Status line (Set-UICanvasStatus): one line under the page, shown while it has text ────────────────
        private string _statusText = "";
        public string StatusText { get { return _statusText; } }
        private string _statusKind = "";
        public string StatusKind { get { return _statusKind; } }
        public bool HasStatus { get { return !string.IsNullOrEmpty(_statusText); } }
        public void SetStatus(string text, string kind)
        {
            _statusText = text ?? ""; _statusKind = (kind ?? "").Trim().ToLowerInvariant();
            OnPropertyChanged(nameof(StatusText)); OnPropertyChanged(nameof(StatusKind)); OnPropertyChanged(nameof(HasStatus));
        }

        public string SidebarHeaderIconOrientation
        {
            get => _sidebarHeaderIconOrientation;
            set
            {
                var normalized = NormalizeOrientation(value);
                if (_sidebarHeaderIconOrientation == normalized) return;
                _sidebarHeaderIconOrientation = normalized;
                OnPropertyChanged(nameof(SidebarHeaderIconOrientation));
            }
        }

        /// <summary>
        /// Gets or sets whether the sidebar is collapsed
        /// </summary>
        private bool _isSidebarCollapsed;
        public bool IsSidebarCollapsed
        {
            get => _isSidebarCollapsed;
            set
            {
                if (_isSidebarCollapsed == value) return;
                _isSidebarCollapsed = value;
                OnPropertyChanged(nameof(IsSidebarCollapsed));
            }
        }

        /// <summary>
        /// True when a multi-page freeform (Canvas) app uses Navigation='Top' — shows a horizontal
        /// tab strip above the content instead of a sidebar.
        /// </summary>
        private bool _showTopNavigation;
        public bool ShowTopNavigation
        {
            get => _showTopNavigation;
            set
            {
                if (_showTopNavigation == value) return;
                _showTopNavigation = value;
                OnPropertyChanged(nameof(ShowTopNavigation));
            }
        }

        /// <summary>Whether the custom title bar strip is shown. Set false (branding.HideTitleBar) for a chromeless
        /// window where a Canvas toolbar is the top chrome; the window stays drag/resizable via WindowChrome.</summary>
        private bool _showTitleBar = true;
        public bool ShowTitleBar
        {
            get => _showTitleBar;
            set { if (_showTitleBar == value) return; _showTitleBar = value; OnPropertyChanged(nameof(ShowTitleBar)); }
        }

        /// <summary>Canvas (freeform) Navigation mode: None / Sidebar / Compact / Top. Persisted so the
        /// sidebar/top-nav state can be re-applied after each page navigation (UpdateCurrentPage resets it).</summary>
        private string _canvasNavigation;

        /// <summary>Re-applies the freeform sidebar/top-nav state from the stored Navigation mode.
        /// Called after UpdateCurrentPage's reset so navigating between canvas pages keeps the chosen chrome.</summary>
        /// <summary>Applies explicit window size/min-size from branding (New-PoshUICanvas -Width/-Height/...),
        /// capped to the screen work area and re-centered. 0 leaves the XAML default.</summary>
        private void ApplyBrandingWindowSize(WizardBranding branding)
        {
            if (branding == null) return;
            if (branding.WindowWidth <= 0 && branding.WindowHeight <= 0 && branding.WindowMinWidth <= 0 && branding.WindowMinHeight <= 0) return;
            var app = System.Windows.Application.Current;
            if (app == null) return;
            // Defer until the window exists/shown (branding is applied before MainWindow is assigned).
            app.Dispatcher.BeginInvoke(new System.Action(() => ApplyBrandingWindowSizeNow(branding)), System.Windows.Threading.DispatcherPriority.Loaded);
        }

        private void ApplyBrandingWindowSizeNow(WizardBranding branding)
        {
            try
            {
                var win = System.Windows.Application.Current?.MainWindow;
                if (win == null) return;
                var wa = System.Windows.SystemParameters.WorkArea;
                if (branding.WindowMinWidth > 0) win.MinWidth = branding.WindowMinWidth;
                if (branding.WindowMinHeight > 0) win.MinHeight = branding.WindowMinHeight;
                if (branding.WindowWidth > 0) win.Width = System.Math.Min(branding.WindowWidth, wa.Width);
                if (branding.WindowHeight > 0) win.Height = System.Math.Min(branding.WindowHeight, wa.Height);
                if (branding.WindowWidth > 0 || branding.WindowHeight > 0)
                {
                    win.Left = wa.Left + System.Math.Max(0, (wa.Width - win.Width) / 2);
                    win.Top = wa.Top + System.Math.Max(0, (wa.Height - win.Height) / 2);
                }
                LoggingService.Info($"Branding window size applied: {win.Width}x{win.Height} (min {win.MinWidth}x{win.MinHeight})", component: "MainWindowViewModel");
            }
            catch (System.Exception ex) { LoggingService.Warn("ApplyBrandingWindowSize failed: " + ex.Message, component: "MainWindowViewModel"); }
        }

        // The -Navigation choice sets the pane's collapsed/expanded state once; after that the pane's menu button owns it, so a page
        // change (which re-applies the chrome) no longer re-expands a pane the user collapsed, or the reverse.
        private bool _navCollapseApplied;

        private void ReapplyFreeformNavigationState()
        {
            if (!IsFreeformMode || string.IsNullOrEmpty(_canvasNavigation)) return;
            string nav = _canvasNavigation.Trim();
            bool singlePage = _wizardSteps != null && _wizardSteps.Count <= 1;
            if (singlePage || nav.Equals("None", StringComparison.OrdinalIgnoreCase))
            {
                IsSidebarHidden = true;
                ShowTopNavigation = false;
            }
            else if (nav.Equals("Compact", StringComparison.OrdinalIgnoreCase))
            {
                IsSidebarHidden = false;
                if (!_navCollapseApplied) { IsSidebarCollapsed = true; _navCollapseApplied = true; }
                ShowTopNavigation = false;
            }
            else if (nav.Equals("Top", StringComparison.OrdinalIgnoreCase))
            {
                IsSidebarHidden = true;
                ShowTopNavigation = true;
            }
            else // Sidebar (full)
            {
                IsSidebarHidden = false;
                if (!_navCollapseApplied) { IsSidebarCollapsed = false; _navCollapseApplied = true; }
                ShowTopNavigation = false;
            }
        }

        /// <summary>
        /// Gets or sets whether the sidebar should be completely hidden.
        /// True when in Workflow mode (sidebar not needed during task execution).
        /// </summary>
        private bool _isSidebarHidden;
        private bool _savedSidebarCollapsedState;
        public bool IsSidebarHidden
        {
            get => _isSidebarHidden;
            set
            {
                LoggingService.Info($"[SIDEBAR] IsSidebarHidden setter called: current={_isSidebarHidden}, new={value}", component: "MainWindowViewModel");
                if (_isSidebarHidden == value) return;
                _isSidebarHidden = value;
                
                // When hiding sidebar, also reset collapsed state to prevent Style trigger conflict
                if (value)
                {
                    _savedSidebarCollapsedState = _isSidebarCollapsed;
                    if (_isSidebarCollapsed)
                    {
                        LoggingService.Info($"[SIDEBAR] Resetting IsSidebarCollapsed to false to prevent Style trigger conflict", component: "MainWindowViewModel");
                        _isSidebarCollapsed = false;
                        OnPropertyChanged(nameof(IsSidebarCollapsed));
                    }
                }
                else if (_savedSidebarCollapsedState)
                {
                    // Restore collapsed state when showing sidebar
                    LoggingService.Info($"[SIDEBAR] Restoring IsSidebarCollapsed to {_savedSidebarCollapsedState}", component: "MainWindowViewModel");
                    _isSidebarCollapsed = _savedSidebarCollapsedState;
                    OnPropertyChanged(nameof(IsSidebarCollapsed));
                }
                
                LoggingService.Info($"[SIDEBAR] IsSidebarHidden changed to {value}, raising PropertyChanged", component: "MainWindowViewModel");
                OnPropertyChanged(nameof(IsSidebarHidden));
            }
        }

        /// <summary>
        /// Returns true when ALL steps are Freeform type.
        /// Freeform mode: no step numbers, no Previous/Next/Finish buttons, free sidebar navigation.
        /// </summary>
        public bool IsFreeformMode
        {
            get
            {
                if (_parsedData?.WizardSteps == null || _parsedData.WizardSteps.Count == 0)
                    return false;
                return _parsedData.WizardSteps.All(s => IsFreeformType(s?.PageType));
            }
        }

        private static string NormalizeOrientation(string orientation)
        {
            var normalized = (orientation ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(normalized))
            {
                return "Left";
            }

            switch (normalized.ToLowerInvariant())
            {
                case "left":
                    return "Left";
                case "right":
                    return "Right";
                case "top":
                    return "Top";
                case "bottom":
                    return "Bottom";
                default:
                    return "Left";
            }
        }

        /// <summary>
        /// Normalizes page type names for backward compatibility.
        /// Maps old names (GenericForm, CardGrid, Card) to new names (Wizard, Dashboard, Workflow).
        /// </summary>
        private static string NormalizePageType(string pageType)
        {
            var normalized = (pageType ?? string.Empty).Trim().ToLowerInvariant();
            switch (normalized)
            {
                case "wizard":
                case "genericform":
                    return "Wizard";
                case "dashboard":
                case "cardgrid":
                    return "Dashboard";
                case "workflow":
                    return "Workflow";
                case "freeform":
                    return "Freeform";
                case "canvas":
                    return "Canvas";
                default:
                    return "Wizard"; // Default to Wizard
            }
        }

        /// <summary>
        /// Checks if a page type represents a Freeform page.
        /// Freeform pages render as either card grids or form-based layouts depending on the page's Layout property.
        /// </summary>
        private static bool IsFreeformType(string pageType)
        {
            var n = NormalizePageType(pageType);
            // Canvas pages use the same free navigation chrome as Freeform (sidebar, no wizard step numbers).
            return n == "Freeform" || n == "Canvas";
        }

        /// <summary>Lazily creates the shared Canvas runtime bridge (one runspace + control registry per app).</summary>
        private Launcher.Controls.CanvasBridge EnsureCanvasBridge()
        {
            if (_canvasBridge == null)
            {
                _canvasBridge = new Launcher.Controls.CanvasBridge(System.Windows.Application.Current.Dispatcher, _definitionFile);
                _canvasBridge.ResultSink = ResultSink;
                _canvasBridge.PageNavigator = NavigateToCanvasPage;
                _canvasBridge.NavLocker = on => { _canvasNoBack = on; OnPropertyChanged(nameof(CanGoBack)); };
                _canvasBridge.BackNavigator = GoBack;
                _canvasBridge.PageBadgeSetter = SetPageBadge;
                _canvasBridge.StatusSetter = SetStatus;
                _canvasBridge.ThemeSetter = SetBaseTheme;
                _canvasBridge.Submitter = () =>
                {
                    // Submit-UICanvas is an intentional completion — close without the "Are you sure?" prompt.
                    _canvasProgrammaticClose = true;
                    try { if (System.Windows.Application.Current.MainWindow != null) System.Windows.Application.Current.MainWindow.Close(); }
                    catch { }
                };
                // New-PoshUICanvas -Backend: loaded before the first page is built, so the first action finds it.
                if (_parsedData != null && _parsedData.Backend != null && _parsedData.Backend.Count > 0)
                    _canvasBridge.LoadBackend(_parsedData.Backend);
            }
            return _canvasBridge;
        }

        /// <summary>Tears down the Canvas runtime (stops live-refresh timers, disposes the runspace).</summary>
        public void ShutdownCanvas()
        {
            try { _canvasBridge?.Shutdown(); } catch { }
        }

        /// <summary>Navigates the canvas to a page by Title, numeric index, or a relative keyword
        /// (next / prev / previous / back / first / last) — from Show-UICanvasPage or a button's NavigateTo.</summary>
        public void NavigateToCanvasPage(string nameOrIndex)
        {
            if (string.IsNullOrWhiteSpace(nameOrIndex) || _parsedData == null || _parsedData.WizardSteps == null) return;
            int count = _parsedData.WizardSteps.Count;
            int idx;
            string token = nameOrIndex.Trim();

            switch (token.ToLowerInvariant())
            {
                case "next": case "forward":  idx = _currentPageIndex + 1; break;
                case "prev": case "previous": case "back": idx = _currentPageIndex - 1; break;
                case "first": idx = 0; break;
                case "last":  idx = count - 1; break;
                default:
                    if (!int.TryParse(token, out idx))
                    {
                        idx = _parsedData.WizardSteps.FindIndex(s =>
                            s != null && string.Equals(s.Title, token, System.StringComparison.OrdinalIgnoreCase));
                    }
                    break;
            }

            // No-backtracking lock (after a workflow step completes): refuse navigation to an earlier page.
            if (_canvasNoBack && idx >= 0 && idx < _currentPageIndex)
            {
                LoggingService.Info($"Canvas navigation locked: back to index {idx} from {_currentPageIndex} blocked.", component: "MainWindowViewModel");
                return;
            }

            if (idx >= 0 && idx < count)
            {
                // Through CurrentStep, so the navigation follows a page shown from a script: its item (or a hidden
                // page's parent) is marked current, and the pane's own next click starts from the right page.
                if (_currentStep == idx + 1) { _currentPageIndex = idx; UpdateCurrentPage(); }
                else CurrentStep = idx + 1;
            }
        }

        /// <summary>True when an icon token is a file path (separators / drive / image extension) rather than a
        /// friendly glyph name or MDL2 char — so nav icons accept both -Icon 'home' and -Icon 'C:\ic.png'.</summary>
        private static bool IconTokenLooksLikePath(string token)
        {
            if (string.IsNullOrEmpty(token)) return false;
            if (token.IndexOfAny(new[] { '\\', '/', ':' }) >= 0) return true;
            foreach (var ext in new[] { ".png", ".jpg", ".jpeg", ".ico", ".bmp", ".gif" })
                if (token.EndsWith(ext, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private string ResolvePathRelativeToScript(string path)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(path)) return null;
                if (System.IO.Path.IsPathRooted(path)) return path;
                string scriptDir = string.IsNullOrEmpty(ScriptPath) ? Environment.CurrentDirectory : System.IO.Path.GetDirectoryName(ScriptPath);
                string abs = System.IO.Path.GetFullPath(System.IO.Path.Combine(scriptDir ?? string.Empty, path));
                return abs;
            }
            catch (Exception ex)
            {
                LoggingService.Warn($"Failed to resolve path '{path}' relative to script: {ex.Message}", component: "MainWindowViewModel");
                return null;
            }
        }

        public string WindowTitle
        {
            get => _windowTitle;
            set
            {
                _windowTitle = value;
                OnPropertyChanged(nameof(WindowTitle));
            }
        }

        public string WindowTitleIconPath
        {
            get => _windowTitleIconPath;
            set
            {
                if (_windowTitleIconPath == value) return;
                _windowTitleIconPath = value;
                OnPropertyChanged(nameof(WindowTitleIconPath));
            }
        }

        public string SidebarHeaderText
        {
            get => _sidebarHeaderText;
            set
            {
                if (_sidebarHeaderText == value) return;
                _sidebarHeaderText = value;
                OnPropertyChanged(nameof(SidebarHeaderText));
            }
        }

        public string SidebarHeaderIconPath
        {
            get => _sidebarHeaderIconPath;
            set
            {
                if (_sidebarHeaderIconPath == value) return;
                _sidebarHeaderIconPath = value;
                OnPropertyChanged(nameof(SidebarHeaderIconPath));
                
                // Auto-detect if it's a glyph (starts with &#x) and convert to Unicode character
                if (!string.IsNullOrEmpty(value) && value.StartsWith("&#x") && value.EndsWith(";"))
                {
                    try
                    {
                        // Extract hex code: &#xE1D3; -> E1D3
                        string hexCode = value.Substring(3, value.Length - 4);
                        int charCode = Convert.ToInt32(hexCode, 16);
                        string glyphChar = char.ConvertFromUtf32(charCode);
                        LoggingService.Info($"Converting icon glyph: {value} -> hex:{hexCode} -> char:{charCode} -> glyph:{glyphChar}", component: "MainWindowViewModel");
                        SidebarHeaderIconGlyph = glyphChar;
                    }
                    catch (Exception ex)
                    {
                        LoggingService.Error($"Failed to convert icon glyph: {value}", ex, component: "MainWindowViewModel");
                        SidebarHeaderIconGlyph = null;
                    }
                }
                else
                {
                    LoggingService.Info($"Icon path set (not a glyph): {value}", component: "MainWindowViewModel");
                }
            }
        }

        public string SidebarHeaderIconGlyph
        {
            get => _sidebarHeaderIconGlyph;
            set
            {
                if (_sidebarHeaderIconGlyph == value) return;
                _sidebarHeaderIconGlyph = value;
                OnPropertyChanged(nameof(SidebarHeaderIconGlyph));
            }
        }

        public object CurrentPage
        {
            get => _currentPage;
            set
            {
                _currentPage = value;
                OnPropertyChanged(nameof(CurrentPage));

                // Notify Workflow/Freeform-related properties when page changes
                OnPropertyChanged(nameof(IsFreeformMode));
                OnPropertyChanged(nameof(IsSidebarHidden));

            }
        }

        public string ScriptPath
        {
            get => _scriptPath;
            set
            {
                if (_scriptPath == value) return;
                _scriptPath = value;
                OnPropertyChanged(nameof(ScriptPath));
                if (!string.IsNullOrEmpty(_scriptPath))
                {
                    LoadScript(_scriptPath);
                }
            }
        }

        /// <summary>
        /// Gets or sets whether a background operation is in progress.
        /// </summary>
        public bool IsProcessing
        {
            get => _isProcessing;
            set
            {
                if (_isProcessing == value) return;
                _isProcessing = value;
                OnPropertyChanged(nameof(IsProcessing));
            }
        }

        /// <summary>
        /// Gets or sets the message to display during background operations.
        /// </summary>
        public string ProcessingMessage
        {
            get => _processingMessage;
            set
            {
                if (_processingMessage == value) return;
                _processingMessage = value;
                OnPropertyChanged(nameof(ProcessingMessage));
            }
        }

        public MainWindowViewModel()
        {
            Steps = new ObservableCollection<StepItem>();
            _dialogService = new DialogService();

            LoadScriptCommand = new RelayCommand(ExecuteLoadScript);

            System.Windows.Input.CommandManager.InvalidateRequerySuggested();
            LoggingService.Info("MainWindowViewModel created.", component: "MainWindowViewModel");
        }

        public void SetStepsFromScript(List<WizardStep> wizardSteps, string scriptPath)
        {
            try
            {
                LoggingService.Info("SetStepsFromScript called", component: "MainWindowViewModel");
                _wizardSteps = wizardSteps ?? new List<WizardStep>();
                Steps.Clear();
                _pageCache.Clear(); // Clear cached pages when loading new script
                SidebarHeaderIconOrientation = "Left"; // Reset orientation to default
                // Derive a friendly title from the script name (branding can override later)
                WindowTitle = System.IO.Path.GetFileNameWithoutExtension(scriptPath);
                LoggingService.Info($"Adding {_wizardSteps.Count} steps from script", component: "MainWindowViewModel");

                int stepNumber = 1;
                foreach (var step in _wizardSteps)
                {
                    LoggingService.Info($"Adding step {stepNumber}: {step.Title} (Order: {step.Order})", component: "MainWindowViewModel");
                    
                    // Convert icon glyph if present
                    string iconGlyph = null;
                    string iconFilePath = null;
                    
                    // Prioritize IconGlyph property if set
                    string glyphSource = !string.IsNullOrEmpty(step.IconGlyph) ? step.IconGlyph : step.IconPath;

                    if (!string.IsNullOrEmpty(glyphSource) && glyphSource.StartsWith("&#x") && glyphSource.EndsWith(";"))
                    {
                        try
                        {
                            string hexCode = glyphSource.Substring(3, glyphSource.Length - 4);
                            int charCode = Convert.ToInt32(hexCode, 16);
                            iconGlyph = char.ConvertFromUtf32(charCode);
                        }
                        catch (Exception ex)
                        {
                            LoggingService.Error($"Failed to convert icon glyph: {glyphSource}", ex, component: "MainWindowViewModel");
                        }
                    }
                    else if (!string.IsNullOrEmpty(glyphSource) && IconTokenLooksLikePath(glyphSource))
                    {
                        // It's a file path (PNG icon), resolve relative to script
                        iconFilePath = ResolvePathRelativeToScript(glyphSource);
                        LoggingService.Info($"Step '{step.Title}' using PNG icon: {iconFilePath}", component: "MainWindowViewModel");
                    }
                    else if (!string.IsNullOrEmpty(glyphSource))
                    {
                        // A friendly glyph name ('home','server'), a hex code point (0xE80F), or a raw MDL2 glyph.
                        iconGlyph = Launcher.Controls.CanvasControlFactory.ResolveGlyph(glyphSource);
                    }
                    
                    int currentStepNum = stepNumber; // Capture for closure
                    Steps.Add(new StepItem
                    {
                        StepNumber = stepNumber,
                        Title = step.Title,
                        IconGlyph = iconGlyph,
                        IconPath = iconFilePath,
                        ShowConnector = stepNumber < _wizardSteps.Count,
                        IsCurrent = (stepNumber == 1),
                        IsHidden = step.Hidden,
                        ParentTitle = step.Parent,
                        NavigateCommand = new RelayCommand(_ => NavigateToStep(currentStepNum))
                    });
                    stepNumber++;
                }
                
                LoggingService.Info("SetStepsFromScript completed successfully", component: "MainWindowViewModel");
            }
            catch (Exception ex)
            {
                LoggingService.Error("Error in SetStepsFromScript", ex, component: "MainWindowViewModel");
                CurrentPage = new ErrorViewModel("Error setting up steps: " + ex.Message);
                Steps.Clear();
            }
        }

        private void InitializeSteps()
        {
            try
            {
                // Default steps if no script is provided
                Steps.Add(new StepItem { StepNumber = 1, Title = "Personal Info", ShowConnector = true, NavigateCommand = new RelayCommand(_ => NavigateToStep(1)) });
                Steps.Add(new StepItem { StepNumber = 2, Title = "Delivery Address", ShowConnector = true, NavigateCommand = new RelayCommand(_ => NavigateToStep(2)) });
                Steps.Add(new StepItem { StepNumber = 3, Title = "Billing Address", ShowConnector = true, NavigateCommand = new RelayCommand(_ => NavigateToStep(3)) });
                Steps.Add(new StepItem { StepNumber = 4, Title = "Payment", ShowConnector = true, NavigateCommand = new RelayCommand(_ => NavigateToStep(4)) });
                Steps.Add(new StepItem { StepNumber = 5, Title = "Confirmation", ShowConnector = false, NavigateCommand = new RelayCommand(_ => NavigateToStep(5)) });
            }
            catch (Exception ex)
            {
                LoggingService.Error("Error in InitializeSteps", ex, component: "MainWindowViewModel");
            }
        }

        /// <summary>
        /// Navigate to a specific step (used by sidebar click navigation in dashboard mode)
        /// </summary>
        private void NavigateToStep(int stepNumber)
        {
            if (stepNumber < 1 || stepNumber > Steps.Count)
            {
                LoggingService.Warn($"Invalid step number: {stepNumber}", component: "MainWindowViewModel");
                return;
            }
            
            LoggingService.Info($"NavigateToStep called: {stepNumber}", component: "MainWindowViewModel");
            
            // Navigate to the target step
            CurrentStep = stepNumber;
        }

        private void UpdateCurrentPage()
        {
            LoggingService.Trace(">>> UpdateCurrentPage START", component: "MainWindowViewModel");
            // A Canvas app re-applies its chosen Navigation chrome on every page change, so it survives without a flicker.
            if (IsFreeformMode && !string.IsNullOrEmpty(_canvasNavigation)) ReapplyFreeformNavigationState();
            else IsSidebarHidden = false;

            if (_parsedData == null || _parsedData.WizardSteps == null || _currentPageIndex < 0 || _currentPageIndex >= _parsedData.WizardSteps.Count)
            {
                CurrentPage = null;
                LoggingService.Trace("<<< UpdateCurrentPage END (no valid data or index)", component: "MainWindowViewModel");
                return;
            }
            var currentStepInfo = _parsedData.WizardSteps[_currentPageIndex];
            object cached;
            if (_pageCache.TryGetValue(_currentPageIndex, out cached))
            {
                LoggingService.Info($"Using CACHED page for index {_currentPageIndex} ('{currentStepInfo?.Title}')", component: "MainWindowViewModel");
                CurrentPage = cached;
                return;
            }
            object newPage;
            if (currentStepInfo.PageType == "Canvas")
            {
                newPage = new CanvasViewModel(currentStepInfo, EnsureCanvasBridge());
            }
            else
            {
                LoggingService.Warn($"Unknown PageType encountered: '{currentStepInfo.PageType}' for step '{currentStepInfo.Title}'", component: "MainWindowViewModel");
                newPage = new ErrorViewModel($"Unknown page type '{currentStepInfo.PageType}' encountered.");
            }
            _pageCache[_currentPageIndex] = newPage;
            CurrentPage = newPage;
            LoggingService.Trace("<<< UpdateCurrentPage END", component: "MainWindowViewModel");
        }

        private void ExecuteLoadScript(object parameter)
        {
            string path = parameter as string;
            if (!string.IsNullOrEmpty(path))
            {
                LoadScript(path);
            }
            else
            {
                LoggingService.Warn("ExecuteLoadScript called with null or empty parameter.", component: "MainWindowViewModel");
            }
        }

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            // --- ADDED Logging for CurrentPage specifically ---
            if (propertyName == nameof(CurrentPage))
            {
                LoggingService.Debug($"--> OnPropertyChanged triggered for CurrentPage. New type: {CurrentPage?.GetType().Name ?? "null"}", component: "MainWindowViewModel");
            }
            // --- END Logging ---
            
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            LogViewModelState(); // Keep this call if it provides useful general state logging
        }

        private void LoadScript(string scriptPath)
        {
            LoggingService.Info($"Attempting to load script: {scriptPath}", component: "MainWindowViewModel");
            
            // Security validation
            if (!SecurityValidator.ValidateScriptPath(scriptPath, out string validationError))
            {
                string errorMsg = $"Script path validation failed: {validationError}";
                LoggingService.Error(errorMsg, component: "MainWindowViewModel");
                CurrentPage = new ErrorViewModel(errorMsg);
                _parsedData = null;
                _wizardSteps.Clear();
                Steps.Clear();
                this._scriptPath = null;
                OnPropertyChanged(nameof(ScriptPath));
                _currentPageIndex = -1;
                return;
            }
            
            // Compute hash for integrity verification
            _scriptHash = SecurityValidator.ComputeFileHash(scriptPath);
            _scriptLoadTime = DateTime.UtcNow;
            
            if (_scriptHash == null)
            {
                string errorMsg = "Failed to compute script hash for security verification";
                LoggingService.Error(errorMsg, component: "MainWindowViewModel");
                AuditLogger.LogSecurityViolation("Hash Computation Failed", scriptPath);
                CurrentPage = new ErrorViewModel(errorMsg);
                return;
            }
            
            // Log script load to audit log
            AuditLogger.LogScriptLoad(scriptPath, _scriptHash);

            // --- ADDED: Set the internal field --- 
            this._scriptPath = scriptPath; // Store the validated script path
            _definitionFile = scriptPath;   // the result file lands beside it on Submit
            OnPropertyChanged(nameof(ScriptPath)); // Notify UI if bound
            LoggingService.Info($"Internal _scriptPath field set to: {this._scriptPath}", component: "MainWindowViewModel");
            // --- END ADDED --- 

            try
            {
                // Verify hash hasn't changed (TOCTOU protection)
                string currentHash = SecurityValidator.ComputeFileHash(scriptPath);
                if (!string.Equals(_scriptHash, currentHash, StringComparison.OrdinalIgnoreCase))
                {
                    AuditLogger.LogSecurityViolation("Script Modified After Load", 
                        $"File: {scriptPath}\nOriginal Hash: {_scriptHash}\nCurrent Hash: {currentHash}");
                    throw new SecurityException("Script file was modified after initial load. This may indicate tampering.");
                }
                
                // Now use the argument (which is the same as the field we just set)
                LoggingService.Info($"Loading wizard steps from: {scriptPath}", component: "MainWindowViewModel");
                
                WizardBranding branding;
                // The engine takes one input: a Canvas definition (JSON). The .ps1 reflection path left with the Wizard template.
                _parsedData = JsonDefinitionLoader.LoadFromJson(scriptPath, out branding);
                ApplyLoadedData(branding, scriptPath);
            }
            catch (Exception ex) { FailLoad("Error in LoadScript", ex); }
        }

        /// <summary>
        /// Loads a definition that already exists as an object (app mode, 2.0): the script that runs inside
        /// PoshUI.exe hands its definition over without writing a file, and the submitted values go back through
        /// <see cref="ResultSink"/> instead of a result file. <paramref name="sourcePath"/> is the calling script
        /// (relative branding paths resolve beside it) or null (they resolve in the current folder).
        /// </summary>
        public void LoadDefinition(Launcher.Models.UIDefinitionJson definition, string sourcePath)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            LoggingService.Info("Loading an in-process definition" + (string.IsNullOrEmpty(sourcePath) ? "" : " for " + sourcePath), component: "MainWindowViewModel");
            _scriptHash = null;
            _scriptLoadTime = DateTime.UtcNow;
            _definitionFile = null;   // no result file: Submit goes to the sink
            this._scriptPath = sourcePath;
            OnPropertyChanged(nameof(ScriptPath));
            try
            {
                WizardBranding branding;
                _parsedData = JsonDefinitionLoader.FromDefinition(definition, out branding);
                ApplyLoadedData(branding, sourcePath ?? "definition");
            }
            catch (Exception ex) { FailLoad("Error in LoadDefinition", ex); }
        }

        /// <summary>Receives the submitted values (as the JSON the result file would hold) when the definition came
        /// in as an object; null means Submit writes the result file beside the definition file, as before.</summary>
        public Action<string> ResultSink { get; set; }

        private void FailLoad(string what, Exception ex)
        {
            LoggingService.Error(what, ex, "MainWindowViewModel");
            CurrentPage = new ErrorViewModel("Error loading script: " + ex.Message);
            _parsedData = null;
            _wizardSteps.Clear();
            Steps.Clear();
            this._scriptPath = null; // Clear internal path on error
            OnPropertyChanged(nameof(ScriptPath)); // Notify UI if bound
            _currentPageIndex = -1;
        }

        /// <summary>The tail of every load, shared by the file path and the in-process definition: the steps, the
        /// branding, the theme, the navigation mode and the first page.</summary>
        private void ApplyLoadedData(WizardBranding branding, string sourceName)
        {
                _wizardSteps = _parsedData?.WizardSteps ?? new List<WizardStep>(); 
                
                LoggingService.Info($"Loaded {_wizardSteps.Count} steps from {sourceName}.", component: "MainWindowViewModel");
                
                foreach (var step in _wizardSteps) {
                    LoggingService.Trace($"  - Step: {step.Title}, Order: {step.Order}, Params: {step.Parameters.Count}", component: "MainWindowViewModel");
                    foreach (var param in step.Parameters) {
                         LoggingService.Trace($"    - Param: {param.Name}, Type: {param.ParameterType}, Mandatory: {param.IsMandatory}", component: "MainWindowViewModel");
                    }
                }

                // Clear state BEFORE creating new ViewModels
                _pageCache.Clear(); // Clear cached pages when loading new script

                // Pass the argument scriptPath here, as SetStepsFromScript might use it for WindowTitle
                // SetStepsFromScript clears FormData and creates ParameterViewModels
                SetStepsFromScript(_wizardSteps, sourceName);


                // Apply branding after steps are set so it can override defaults
                if (branding != null)
                {
                    LoggingService.Info("Applying WizardBranding from script", component: "MainWindowViewModel");
                    ShowTitleBar = !branding.HideTitleBar;   // chromeless when a Canvas toolbar is the top chrome
                    // Apply explicit texts first
                    if (!string.IsNullOrWhiteSpace(branding.WindowTitleText))
                    {
                        WindowTitle = branding.WindowTitleText;
                    }
                    if (!string.IsNullOrWhiteSpace(branding.SidebarHeaderText))
                    {
                        SidebarHeaderText = branding.SidebarHeaderText;
                    }

                    // Apply icons and conditionally suppress default texts when only an icon is specified
                    if (!string.IsNullOrWhiteSpace(branding.WindowTitleIcon))
                    {
                        WindowTitleIconPath = ResolvePathRelativeToScript(branding.WindowTitleIcon);
                        if (string.IsNullOrWhiteSpace(branding.WindowTitleText))
                        {
                            // Icon present but no explicit title text -> clear default title text
                            // Icon present but no explicit title text -> suppress default title text
                            WindowTitle = string.Empty;
                        }
                    }

                    if (!string.IsNullOrWhiteSpace(branding.SidebarHeaderIcon))
                    {
                        // Check if it's a glyph (starts with &#x) - don't resolve as path
                        if (branding.SidebarHeaderIcon.StartsWith("&#x"))
                        {
                            SidebarHeaderIconPath = branding.SidebarHeaderIcon; // Use glyph as-is
                            LoggingService.Info($"Using sidebar icon glyph: {branding.SidebarHeaderIcon}", component: "MainWindowViewModel");
                        }
                        else
                        {
                            SidebarHeaderIconPath = ResolvePathRelativeToScript(branding.SidebarHeaderIcon);
                            LoggingService.Info($"Resolved sidebar icon path: {SidebarHeaderIconPath}", component: "MainWindowViewModel");
                        }
                        if (string.IsNullOrWhiteSpace(branding.SidebarHeaderText))
                        {
                            // Icon present but no explicit sidebar text -> suppress default sidebar header text
                            SidebarHeaderText = string.Empty;
                        }
                    }
                    if (!string.IsNullOrWhiteSpace(branding.SidebarHeaderIconOrientation))
                    {
                        SidebarHeaderIconOrientation = branding.SidebarHeaderIconOrientation;
                        LoggingService.Info($"Applied sidebar icon orientation: {SidebarHeaderIconOrientation}", component: "MainWindowViewModel");
                    }
                    // Before the theme is applied, so the very first apply already translates author colours.
                    Launcher.Controls.CanvasTheme.SetColorMap(branding.ThemeColorMap, branding.ThemeColorMapMode, branding.ThemeColorMapKeepGlow);
                    Launcher.Controls.CanvasLook.Set(branding.Look);   // before the theme: the Fluent palette goes in with it
                    if (!string.IsNullOrWhiteSpace(branding.Theme) || (branding.ThemeOverrides != null && branding.ThemeOverrides.Count > 0)
                        || (branding.ThemeOverridesLight != null && branding.ThemeOverridesLight.Count > 0)
                        || (branding.ThemeOverridesDark != null && branding.ThemeOverridesDark.Count > 0))
                    {
                        ApplyThemeFromBranding(branding.Theme, branding.ThemeOverrides, branding.ThemeOverridesLight, branding.ThemeOverridesDark);
                        LoggingService.Info($"Applied theme from branding: {branding.Theme ?? "Auto"}" + 
                            (branding.ThemeOverrides != null && branding.ThemeOverrides.Count > 0 ? $" (ThemeOverrides: {branding.ThemeOverrides.Count} slots)" : "") +
                            (branding.ThemeOverridesLight != null && branding.ThemeOverridesLight.Count > 0 ? $" (Light: {branding.ThemeOverridesLight.Count} slots)" : "") +
                            (branding.ThemeOverridesDark != null && branding.ThemeOverridesDark.Count > 0 ? $" (Dark: {branding.ThemeOverridesDark.Count} slots)" : ""), component: "MainWindowViewModel");
                    }
                    if (branding.DisableAnimations)
                    {
                        IsAnimationsEnabled = false;
                        LoggingService.Info("Animations disabled via branding", component: "MainWindowViewModel");
                    }

                    // Freeform (Canvas): honor Navigation mode (None / Sidebar / Compact / Top).
                    if (IsFreeformMode)
                    {
                        _canvasNavigation = (branding.Navigation ?? "None").Trim();
                        ReapplyFreeformNavigationState();
                        LoggingService.Info($"Freeform navigation: Navigation='{_canvasNavigation}', Pages={_wizardSteps?.Count ?? 0}, SidebarHidden={IsSidebarHidden}, SidebarCollapsed={IsSidebarCollapsed}, TopNav={ShowTopNavigation}", component: "MainWindowViewModel");
                    }

                    // Optional explicit window sizing from New-PoshUICanvas -Width/-Height/-MinWidth/-MinHeight.
                    ApplyBrandingWindowSize(branding);
                }

                // The first page, created directly; the step indicator catches up on the dispatcher.
                if (_wizardSteps != null && _wizardSteps.Count > 0)
                {
                    _currentPageIndex = 0;
                    var firstStepInfo = _wizardSteps[0];
                    LoggingService.Trace($"Directly creating initial page (Index 0): Title='{firstStepInfo.Title}', Type='{firstStepInfo.PageType}'", component: "MainWindowViewModel");
                    if (firstStepInfo.PageType == "Canvas")
                    {
                        CurrentPage = new CanvasViewModel(firstStepInfo, EnsureCanvasBridge());
                    }
                    else
                    {
                        LoggingService.Error($"Unsupported first page type: {firstStepInfo.PageType}", component: "MainWindowViewModel");
                        CurrentPage = new ErrorViewModel($"Unsupported first page type: {firstStepInfo.PageType}");
                        return;
                    }
                    LoggingService.Info($"Initial CurrentPage set directly to type {CurrentPage?.GetType().Name}", component: "MainWindowViewModel");
                    System.Windows.Application.Current.Dispatcher.BeginInvoke(
                        DispatcherPriority.Background,
                        new Action(() => UpdateStepCurrentState(0, 1)));
                }
                else
                {
                    CurrentPage = null; // No steps loaded
                }
        }

        private void UpdateStepCurrentState(int previousStep, int currentStep)
        {
            if (Steps == null || !Steps.Any()) return;

            // The page on screen decides, not the caller's numbers: the first call is posted at startup and can land
            // after a script has already moved to another page, which left two items marked.
            if (_currentStep >= 1 && _currentStep <= Steps.Count) currentStep = _currentStep;
            int currentZeroBased = currentStep - 1;
            foreach (var s in Steps) s.IsCurrent = false;

            if (currentZeroBased >= 0 && currentZeroBased < Steps.Count)
            {
                var currentItem = Steps[currentZeroBased];
                if (currentItem != null)
                {
                    currentItem.IsCurrent = true;
                    // A hidden page (Add-UICanvasPage -Hidden -Parent) keeps its section selected in the navigation.
                    if (currentItem.IsHidden && !string.IsNullOrEmpty(currentItem.ParentTitle))
                        foreach (var s in Steps) if (!s.IsHidden && string.Equals(s.Title, currentItem.ParentTitle, StringComparison.OrdinalIgnoreCase)) s.IsCurrent = true;
                }
            }
            else
            {
                LoggingService.Warn($"Warning: CurrentStep index {currentStep} is out of bounds for Steps collection ({Steps.Count} items).", component: "MainWindowViewModel");
            }
        }

        private void LogViewModelState()
        {
            LoggingService.Trace($"ViewModel State: CurrentStep={CurrentStep}, CurrentPageIndex={_currentPageIndex}, PageType={CurrentPage?.GetType()?.Name}", component: "MainWindowViewModel");
        }

        private bool IsSystemDarkTheme()
        {
            try
            {
                const string personalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
                using (var key = Registry.CurrentUser.OpenSubKey(personalizeKey))
                {
                    if (key != null)
                    {
                        var value = key.GetValue("AppsUseLightTheme");
                        if (value is int intValue)
                        {
                            return intValue == 0;
                        }

                        if (value != null && int.TryParse(value.ToString(), out int parsedValue))
                        {
                            return parsedValue == 0;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LoggingService.Warn($"Failed to read system theme preference: {ex.Message}", component: "MainWindowViewModel");
            }

            // Default to light theme if detection fails
            return false;
        }

        // Apply theme from wizard branding using ThemeBuilder
        // Supports single-mode (themeOverrides for both) and dual-mode (separate light/dark overrides)
        private void ApplyThemeFromBranding(string theme, Dictionary<string, string> themeOverrides = null,
            Dictionary<string, string> themeOverridesLight = null, Dictionary<string, string> themeOverridesDark = null)
        {
            if (string.IsNullOrWhiteSpace(theme) && (themeOverrides == null || themeOverrides.Count == 0)
                && (themeOverridesLight == null || themeOverridesLight.Count == 0)
                && (themeOverridesDark == null || themeOverridesDark.Count == 0))
                return;

            // Store overrides for theme toggle re-application
            _themeOverridesSingle = themeOverrides;
            _themeOverridesLight = themeOverridesLight;
            _themeOverridesDark = themeOverridesDark;
            _hasDualThemeOverrides = (themeOverridesLight != null && themeOverridesLight.Count > 0)
                                  || (themeOverridesDark != null && themeOverridesDark.Count > 0);

            // Normalize theme value
            if (!string.IsNullOrWhiteSpace(theme))
                theme = theme.Trim();
            
            // Determine if dark mode for initial apply
            bool isDark = false;
            if (theme != null && theme.Equals("Dark", StringComparison.OrdinalIgnoreCase))
                isDark = true;
            else if (theme != null && theme.Equals("Auto", StringComparison.OrdinalIgnoreCase))
                isDark = IsSystemDarkTheme();

            // Pick the right overrides for initial apply
            var effectiveOverrides = GetEffectiveOverrides(isDark);

            ApplyThemeInternal(isDark ? "/Assets/DarkTheme.xaml" : "/Assets/Fluent.xaml", effectiveOverrides, theme);
        }

        /// <summary>
        /// Called by the theme toggle button to re-apply custom overrides after switching base theme.
        /// </summary>
        public void ReapplyThemeOverrides(bool isDarkTheme)
        {
            var effectiveOverrides = GetEffectiveOverrides(isDarkTheme);
            string themePath = isDarkTheme ? "/Assets/DarkTheme.xaml" : "/Assets/Fluent.xaml";
            ApplyThemeInternal(themePath, effectiveOverrides, isDarkTheme ? "Dark" : "Light");
        }

        /// <summary>Set-UICanvasTheme's entry point. Same result as the title-bar toggle, with or without
        /// custom overrides; ApplyThemeInternal raises ThemeChanged, which re-syncs the toggle.</summary>
        public void SetBaseTheme(bool isDarkTheme)
        {
            if (HasCustomThemeOverrides) ReapplyThemeOverrides(isDarkTheme);
            else ApplyThemeInternal(isDarkTheme ? "/Assets/DarkTheme.xaml" : "/Assets/Fluent.xaml", null, isDarkTheme ? "Dark" : "Light");
        }

        /// <summary>
        /// Returns true if any custom theme overrides are stored (single or dual mode).
        /// </summary>
        public bool HasCustomThemeOverrides
        {
            get
            {
                return (_themeOverridesSingle != null && _themeOverridesSingle.Count > 0)
                    || _hasDualThemeOverrides;
            }
        }

        /// <summary>
        /// Gets the effective overrides for the given theme mode.
        /// Dual-mode: returns the light or dark overrides. Single-mode: returns the shared overrides.
        /// </summary>
        private Dictionary<string, string> GetEffectiveOverrides(bool isDark)
        {
            if (_hasDualThemeOverrides)
            {
                var modeOverrides = isDark ? _themeOverridesDark : _themeOverridesLight;
                // Mode-specific overrides already have the base merged in (done by PowerShell side)
                if (modeOverrides != null && modeOverrides.Count > 0)
                    return modeOverrides;
                // Fallback to single overrides if mode-specific is empty
                return _themeOverridesSingle;
            }
            return _themeOverridesSingle;
        }

        /// <summary>
        /// Core theme application: swaps base theme dict and applies custom overrides.
        /// </summary>
        private void ApplyThemeInternal(string themePath, Dictionary<string, string> overrides, string themeLabel)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                try
                {
                    var merged = Application.Current.Resources.MergedDictionaries;
                    
                    // Remove existing theme dictionaries and custom theme overlays
                    for (int i = merged.Count - 1; i >= 0; i--)
                    {
                        var dict = merged[i];
                        var src = dict.Source;
                        if (src != null)
                        {
                            var s = src.OriginalString ?? string.Empty;
                            if (s.EndsWith("/Assets/Fluent.xaml", StringComparison.OrdinalIgnoreCase) ||
                                s.EndsWith("/Assets/DarkTheme.xaml", StringComparison.OrdinalIgnoreCase))
                            {
                                merged.RemoveAt(i);
                            }
                        }
                        // Remove previously loaded custom theme overlays (no Source, tagged)
                        else if (src == null && dict.Contains("_PoshUICustomTheme"))
                        {
                            merged.RemoveAt(i);
                        }
                    }
                    
                    // Insert base theme
                    var newDict = new ResourceDictionary { Source = new Uri(themePath, UriKind.Relative) };
                    merged.Insert(0, newDict);
                    LoggingService.Info($"Base theme applied: {themeLabel ?? "Light"} -> {themePath}", component: "MainWindowViewModel");

                    // -Look Fluent: the Windows 11 palette for this mode, over the base and under Set-UITheme's slots.
                    Launcher.Controls.CanvasLook.ApplyResources(merged, themePath.EndsWith("/Assets/DarkTheme.xaml", StringComparison.OrdinalIgnoreCase));
                    
                    // Apply theme overrides from Set-UITheme hashtable via ThemeBuilder
                    if (overrides != null && overrides.Count > 0)
                    {
                        var customDict = ThemeBuilder.BuildResourceDictionary(overrides);
                        if (customDict != null)
                        {
                            // Add at end so custom overrides have HIGHEST priority (WPF searches last-to-first)
                            merged.Add(customDict);
                            LoggingService.Info($"Theme overrides applied: {overrides.Count} slots via ThemeBuilder (mode: {themeLabel})", component: "MainWindowViewModel");
                        }
                    }
                    
                    // Diagnostic: log resolved brush values to verify theme overrides are taking effect
                    try
                    {
                        var bodyFg = Application.Current.TryFindResource("BodyForegroundBrush") as System.Windows.Media.SolidColorBrush;
                        var tbBg = Application.Current.TryFindResource("TextBoxBackgroundBrush") as System.Windows.Media.SolidColorBrush;
                        var contentBg = Application.Current.TryFindResource("ContentBackgroundBrush") as System.Windows.Media.SolidColorBrush;
                        LoggingService.Info($"[THEME-DIAG] BodyForegroundBrush={bodyFg?.Color}, TextBoxBackgroundBrush={tbBg?.Color}, ContentBackgroundBrush={contentBg?.Color}", component: "MainWindowViewModel");
                    }
                    catch { }
                    
                    // Recolour canvas controls already on screen (live theme + author brushes, glows).
                    Launcher.Controls.CanvasTheme.OnThemeApplied(themePath.EndsWith("/Assets/Fluent.xaml", StringComparison.OrdinalIgnoreCase));

                    // Notify custom controls to refresh
                    ThemeManager.NotifyThemeChanged();

                    // Notify UI to sync theme toggle button
                    ThemeChanged?.Invoke(this, EventArgs.Empty);
                }
                catch (Exception ex)
                {
                    LoggingService.Error($"Failed to apply theme: {themeLabel}", ex, component: "MainWindowViewModel");
                }
            });
        }

        // Exposed for window closing validation
        public bool CanClose(out string message)
        {
            message = null;

            // Canvas Submit-UICanvas (or other programmatic close) bypasses the confirmation prompt.
            if (_canvasProgrammaticClose) return true;
            // Freeform/canvas apps close freely (no data-loss confirmation like the wizard).
            if (IsFreeformMode) return true;

            // Show themed confirmation dialog when user tries to close
            return Views.MessageDialog.ShowConfirmation(
                "Are you sure you want to close the application?",
                "Confirm Close");
        }

        #region Workflow Support

        #endregion
    }
} 