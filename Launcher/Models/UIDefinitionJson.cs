// Copyright (c) 2025 Kanders-II. All rights reserved.
// Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace Launcher.Models
{
    [DataContract]
    public class UIDefinitionJson
    {
        [DataMember(Name = "Title")]
        public string Title { get; set; }

        [DataMember(Name = "Description")]
        public string Description { get; set; }

        [DataMember(Name = "Template")]
        public string Template { get; set; }

        [DataMember(Name = "Theme")]
        public string Theme { get; set; }

        [DataMember(Name = "AllowCancel")]
        public bool AllowCancel { get; set; } = true;

        [DataMember(Name = "GridColumns")]
        public int GridColumns { get; set; } = 2;

        [DataMember(Name = "Branding")]
        public UIBrandingJson Branding { get; set; }

        [DataMember(Name = "Steps")]
        public List<UIStepJson> Steps { get; set; } = new List<UIStepJson>();

        /// <summary>New-PoshUICanvas -Backend (2.0): full paths of .ps1/.psm1/.psd1 files loaded into every runspace an
        /// action runs in.</summary>
        [DataMember(Name = "Backend")]
        public List<string> Backend { get; set; } = new List<string>();

        /// <summary>A sealed project (Show-PoshUIProject -RequireSigned): full path -> SHA-256 of every file the engine
        /// loads from disk. Absent for everything else.</summary>
        [DataMember(Name = "Integrity")]
        public Dictionary<string, string> Integrity { get; set; }
    }

    [DataContract]
    public class UIBrandingJson
    {
        [DataMember(Name = "WindowTitleText")]
        public string WindowTitleText { get; set; }

        [DataMember(Name = "HideTitleBar")]
        public bool HideTitleBar { get; set; }

        [DataMember(Name = "WindowTitleIcon")]
        public string WindowTitleIcon { get; set; }

        [DataMember(Name = "SidebarHeaderText")]
        public string SidebarHeaderText { get; set; }

        [DataMember(Name = "SidebarHeaderIcon")]
        public string SidebarHeaderIcon { get; set; }

        [DataMember(Name = "SidebarHeaderIconPath")]
        public string SidebarHeaderIconPath { get; set; }

        [DataMember(Name = "SidebarHeaderIconOrientation")]
        public string SidebarHeaderIconOrientation { get; set; }

        [DataMember(Name = "Look")]
        public string Look { get; set; }   // Classic (default) or Fluent: the control styles and palette

        [DataMember(Name = "Theme")]
        public string Theme { get; set; }

        [DataMember(Name = "ThemeOverrides")]
        public Dictionary<string, string> ThemeOverrides { get; set; }

        [DataMember(Name = "ThemeOverridesLight")]
        public Dictionary<string, string> ThemeOverridesLight { get; set; }

        [DataMember(Name = "ThemeOverridesDark")]
        public Dictionary<string, string> ThemeOverridesDark { get; set; }

        /// <summary>Set-UITheme -ColorMap: author colour -> its replacement in ThemeColorMapMode.</summary>
        [DataMember(Name = "ThemeColorMap")]
        public Dictionary<string, string> ThemeColorMap { get; set; }

        [DataMember(Name = "ThemeColorMapMode")]
        public string ThemeColorMapMode { get; set; }

        [DataMember(Name = "ThemeColorMapKeepGlow")]
        public bool ThemeColorMapKeepGlow { get; set; }

        [DataMember(Name = "DisableAnimations")]
        public bool DisableAnimations { get; set; }

        [DataMember(Name = "OriginalScriptName")]
        public string OriginalScriptName { get; set; }

        [DataMember(Name = "OriginalScriptPath")]
        public string OriginalScriptPath { get; set; }

        [DataMember(Name = "Navigation")]
        public string Navigation { get; set; }

        // Optional window sizing (canvas apps): 0 = use the XAML default.
        [DataMember(Name = "WindowWidth")]
        public double WindowWidth { get; set; }

        [DataMember(Name = "WindowHeight")]
        public double WindowHeight { get; set; }

        [DataMember(Name = "WindowMinWidth")]
        public double WindowMinWidth { get; set; }

        [DataMember(Name = "WindowMinHeight")]
        public double WindowMinHeight { get; set; }

        [DataMember(Name = "GridColumns")]
        public int GridColumns { get; set; }
    }

    [DataContract]
    public class UIStepJson
    {
        [DataMember(Name = "Name")]
        public string Name { get; set; }

        [DataMember(Name = "Title")]
        public string Title { get; set; }

        [DataMember(Name = "Description")]
        public string Description { get; set; }

        [DataMember(Name = "Order")]
        public int Order { get; set; }

        [DataMember(Name = "Type")]
        public string Type { get; set; }

        [DataMember(Name = "Icon")]
        public string Icon { get; set; }

        // A page kept out of the navigation (a detail page reached from a button); Parent names the page whose
        // navigation item stays selected while it shows.
        [DataMember(Name = "Hidden")]
        public bool Hidden { get; set; }

        [DataMember(Name = "Parent")]
        public string Parent { get; set; }

        [DataMember(Name = "Layout")]
        public string Layout { get; set; }

        // ── Canvas page-layout-root options (additive; only used when a Canvas page declares a -Layout). ──
        [DataMember(Name = "Columns")]
        public int Columns { get; set; }

        [DataMember(Name = "ColumnWidths")]
        public string ColumnWidths { get; set; }

        [DataMember(Name = "Spacing")]
        public double Spacing { get; set; }

        [DataMember(Name = "Padding")]
        public string Padding { get; set; }

        [DataMember(Name = "Controls")]
        public List<UIControlJson> Controls { get; set; }

    }

    [DataContract]
    public class UIControlJson
    {
        [DataMember(Name = "Name")]
        public string Name { get; set; }

        [DataMember(Name = "Type")]
        public string Type { get; set; }

        [DataMember(Name = "Label")]
        public string Label { get; set; }

        [DataMember(Name = "Default")]
        public object Default { get; set; }

        [DataMember(Name = "Width")]
        public double Width { get; set; }

        [DataMember(Name = "Choices")]
        public List<string> Choices { get; set; }

        [DataMember(Name = "Properties")]
        public Dictionary<string, object> Properties { get; set; }

        // ── Canvas (free-form) members. Additive; ignored by Wizard/Dashboard paths. ──
        [DataMember(Name = "X")]
        public double X { get; set; }

        [DataMember(Name = "Y")]
        public double Y { get; set; }

        [DataMember(Name = "Height")]
        public double Height { get; set; }

        [DataMember(Name = "ZIndex")]
        public int ZIndex { get; set; }

        [DataMember(Name = "Action")]
        public string Action { get; set; }

        /// <summary>-Async (2.0): the Action runs as a background job named after the control instead of on the
        /// gated runspace. See CanvasAsync.cs for the contract.</summary>
        [DataMember(Name = "Async")]
        public bool Async { get; set; }

        // Name -> script map for controls declared inside an Add-UICanvasXaml block. XamlReader gives
        // those elements no Def of their own, so without this a named <Button> inside injected XAML
        // raises Clicked and finds nothing to run.
        [DataMember(Name = "XamlActions")]
        public Dictionary<string, string> XamlActions { get; set; }

        /// <summary>Runtime-only: which Properties keys the factory actually READ while building this
        /// control. A key supplied but never read is almost always an author mistake - a typo, or a key
        /// that only applies to a different control type (ImageWidth is read for a Banner hero image but
        /// not for a plain Image, which silently rendered icons at full bleed). Reported by
        /// CanvasControlFactory.WarnUnreadProperties instead of being dropped in silence.</summary>
        [IgnoreDataMember]
        public HashSet<string> ReadKeys { get; set; }

        [DataMember(Name = "OnChange")]
        public string OnChange { get; set; }

        [DataMember(Name = "Children")]
        public List<UIControlJson> Children { get; set; }

        [DataMember(Name = "Tooltip")]
        public string Tooltip { get; set; }

        [DataMember(Name = "Visible")]
        public bool? Visible { get; set; }

        [DataMember(Name = "Enabled")]
        public bool? Enabled { get; set; }
    }

    /// <summary>One step of an engine-native Canvas Workflow control. The PS module serializes an array of
    /// these into the control's Properties["StepsJson"]; the factory deserializes and builds WorkflowTaskViewModels.</summary>
    [DataContract]
    public class UIWorkflowStepJson
    {
        [DataMember(Name = "Name")]
        public string Name { get; set; }

        [DataMember(Name = "Detail")]
        public string Detail { get; set; }

        // The step's in-app scriptblock body (as a string). Runs on the WorkflowExecutor's own runspace with
        // $PoshUIWorkflow ($wf) in scope — decoupled from the bridge's serialized gate.
        [DataMember(Name = "Script")]
        public string Script { get; set; }

        [DataMember(Name = "ExpectedSeconds")]
        public int ExpectedSeconds { get; set; }

        [DataMember(Name = "Retry")]
        public int Retry { get; set; }

        [DataMember(Name = "TimeoutSeconds")]
        public int TimeoutSeconds { get; set; }

        // Optional PowerShell condition that, if truthy, skips the step (WorkflowTaskViewModel.SkipCondition).
        [DataMember(Name = "SkipWhen")]
        public string SkipWhen { get; set; }
    }

}
