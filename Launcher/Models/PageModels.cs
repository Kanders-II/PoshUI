// The page-level models the engine keeps from the old reflection parser: a page (WizardStep), its branding, a
// parameter shape. The parser that produced them from .ps1 attributes left with the Wizard template in 2.0.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management.Automation;
using System.Management.Automation.Language;
using System.Management.Automation.Runspaces;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Text;

namespace Launcher.Services
{
    public enum PathSelectorType
    {
        None,  // Default, no selector
        File,  // Use OpenFileDialog
        Folder // Use folder selection logic
    }

    public class ParameterInfo
    {
        public string Name { get; set; }
        public Type ParameterType { get; set; }
        public object DefaultValue { get; set; }
        public bool IsMandatory { get; set; }
        public string Label { get; set; }
        public List<string> ValidateSetChoices { get; set; }
        public string ValidationPattern { get; set; }
        public string ValidationScript { get; set; }
        public double? ControlWidth { get; set; }
        public bool IsSwitch { get; set; }
        public PathSelectorType PathType { get; set; } = PathSelectorType.None; // Add PathType property
        public string PathFilter { get; set; } // File filter (e.g., "*.ps1" or "*.log;*.txt")
        public string DialogTitle { get; set; } // Dialog title for path selectors
        public bool IsListBox { get; set; } // Display as ListBox instead of ComboBox
        public bool IsMultiSelect { get; set; } // Allow multiple selection in ListBox
        // Card properties
        public bool IsCard { get; set; }  // True when WizardCard attribute is present
        public string CardTitle { get; set; }
        public string CardContent { get; set; }
        public string CardImagePath { get; set; }
        public string CardLinkUrl { get; set; }
        public string CardLinkText { get; set; }
        public string CardIconPath { get; set; }
        public string CardIcon { get; set; }  // Segoe MDL2 glyph
        public double? CardImageOpacity { get; set; }
        public string CardBackgroundColor { get; set; }
        public string CardTitleColor { get; set; }
        public string CardContentColor { get; set; }
        public int? CardCornerRadius { get; set; }
        public string CardGradientStart { get; set; }
        public string CardGradientEnd { get; set; }
        // Placeholder marker - true for Welcome/Summary/Branding placeholders
        public bool IsPlaceholder { get; set; }
        public bool IsNumeric { get; set; }
        public double? NumericMinimum { get; set; }
        public double? NumericMaximum { get; set; }
        public double? NumericStep { get; set; }
        public bool NumericAllowDecimal { get; set; }
        public string NumericFormat { get; set; } // Display format (e.g., "C2", "P0", "N2")
        public bool IsDate { get; set; }
        public DateTime? DateMinimum { get; set; }
        public DateTime? DateMaximum { get; set; }
        public string DateFormat { get; set; }
        public bool IsOptionGroup { get; set; }
        public bool OptionGroupHorizontalLayout { get; set; }
        public bool IsMultiLineText { get; set; }
        public int? MultiLineRows { get; set; }
        
        // Enhanced control properties (optional explicit attributes)
        public int? TextBoxMaxLength { get; set; }
        public string TextBoxPlaceholder { get; set; }
        public bool? PasswordShowReveal { get; set; }
        public int? PasswordMinLength { get; set; }
        public string CheckBoxCheckedLabel { get; set; }
        public string CheckBoxUncheckedLabel { get; set; }
        
        // Dynamic parameter properties
        public bool IsDynamic { get; set; }
        public string DataSourceScriptBlock { get; set; }  // Script block as string
        public string DataSourceCsvPath { get; set; }
        public string DataSourceCsvColumn { get; set; }
        public string DataSourceCsvFilter { get; set; }  // Filter script as string
        public List<string> DataSourceDependsOn { get; set; }
        public bool DataSourceAsync { get; set; }
        public bool DataSourceShowRefresh { get; set; }

        // Script cards JSON data (from UIScriptCards attribute)
        public string ScriptCardsJson { get; set; }
        
        // Banner JSON data (from UIBanner attribute)
        public string BannerJson { get; set; }
        
        // Workflow tasks JSON data (from WizardWorkflowTasks attribute)
        public string WorkflowTasksJson { get; set; }

        // Freeform control properties
        public bool IsButton { get; set; }
        public string ButtonStyle { get; set; }  // Primary, Secondary, Danger
        public string ButtonIcon { get; set; }
        public string ButtonIconPath { get; set; }  // Path to custom icon image (PNG, ICO, etc.)
        public string ButtonCategory { get; set; }  // Category name for grouping buttons within category cards
        public string OnClickScript { get; set; }  // Script to execute on click
        public bool IsLabel { get; set; }
        public double? FontSize { get; set; }
        public string FontWeight { get; set; }
        public string Foreground { get; set; }
        public bool IsImage { get; set; }
        public string ImagePath { get; set; }
        public string ImageStretch { get; set; }
        public bool IsSlider { get; set; }
        public double? SliderMin { get; set; }
        public double? SliderMax { get; set; }
        public double? SliderStep { get; set; }
        public bool IsProgressBar { get; set; }
        public double? ProgressMax { get; set; }
        public bool ProgressIndeterminate { get; set; }
        public double? ControlHeight { get; set; }

        // Flyout script execution properties
        public string FlyoutScript { get; set; }  // Script to run in flyout window
        public string FlyoutTitle { get; set; }    // Flyout window title
        public bool FlyoutShowMarkdown { get; set; }  // Render results as Markdown

        // Grid layout properties (Freeform)
        public int GridRow { get; set; } = -1;
        public int GridColumn { get; set; } = -1;
        public int ColumnSpan { get; set; } = 1;
        public int RowSpan { get; set; } = 1;

        // Settings UI category grouping
        public string Category { get; set; }
        public string HelpText { get; set; }
        public string Tab { get; set; }
        public List<string> Tabs { get; set; }

        // Control-level icon (displayed next to label)
        public string IconPath { get; set; }
    }

    public class WizardStep
    {
        public string Title { get; set; }
        public string Description { get; set; }
        public int Order { get; set; }
        public string PageType { get; set; } = "GenericForm"; // Default to GenericForm
        public List<ParameterInfo> Parameters { get; set; } = new List<ParameterInfo>();

        // New properties for structured welcome page
        public string IntroductionText { get; set; }
        public string Prerequisites { get; set; }
        public string SupportLink { get; set; }
        public string IconPath { get; set; }
        public string IconGlyph { get; set; }
        // Canvas: a page kept out of the navigation, and the page whose item stays selected while it shows.
        public bool Hidden { get; set; }
        public string Parent { get; set; }

        // Controls added via Add-WizardBanner, Add-WizardVisualizationCard, etc.
        public System.Collections.IList Controls { get; set; }

        // Canvas page-layout root (null/"Canvas" = absolute free-form; Dock/Grid/VStack/HStack/Wrap = responsive).
        public string PageLayout { get; set; }
        public int PageColumns { get; set; }
        public string PageColumnWidths { get; set; }
        public double PageSpacing { get; set; }
        public string PagePadding { get; set; }
    }

    public class WizardBranding
    {
        public string WindowTitleText { get; set; }
        public string WindowTitleIcon { get; set; }
        public bool HideTitleBar { get; set; }   // chromeless window: a Canvas toolbar is the top chrome
        public string SidebarHeaderText { get; set; }
        public string SidebarHeaderIcon { get; set; }
        public string SidebarHeaderIconOrientation { get; set; }
        public string Theme { get; set; }  // Light, Dark, or Auto
        public string Look { get; set; }   // Classic (default) or Fluent: Windows 11 control styles, palette, accent, font and Mica
        public Dictionary<string, string> ThemeOverrides { get; set; }  // Flat color override dictionary from Set-UITheme
        public Dictionary<string, string> ThemeOverridesLight { get; set; }  // Light-mode specific overrides (merged with base)
        public Dictionary<string, string> ThemeOverridesDark { get; set; }  // Dark-mode specific overrides (merged with base)
        public Dictionary<string, string> ThemeColorMap { get; set; }  // Canvas author colour -> colour in ThemeColorMapMode
        public string ThemeColorMapMode { get; set; }  // Light (default) or Dark: the mode ThemeColorMap translates into
        public bool ThemeColorMapKeepGlow { get; set; }  // keep glows (recoloured) in the mapped mode instead of hiding them
        public bool DisableAnimations { get; set; }  // Disable all UI animations
        public string OriginalScriptName { get; set; }  // For Module API: original calling script name for log files
        public string OriginalScriptPath { get; set; }  // For Module API: original calling script directory for per-execution logs
        public string OriginalScriptFullPath { get; set; }  // For reboot resume: full path to original script
        public bool SkipToWorkflow { get; set; }  // For resume: skip wizard pages and go directly to workflow
        public string LogPath { get; set; }  // Custom log file path
        public string PreviousLogFilePath { get; set; }  // For resume: previous log file to restore content from
        public string Navigation { get; set; }  // Freeform: None, Sidebar, Tabs
        public int GridColumns { get; set; }  // Freeform: number of grid columns (1-6, default 0 = auto)
        public double WindowWidth { get; set; }   // 0 = use XAML default
        public double WindowHeight { get; set; }
        public double WindowMinWidth { get; set; }
        public double WindowMinHeight { get; set; }
    }
}
