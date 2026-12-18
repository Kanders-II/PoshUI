// Copyright (c) 2025 Kanders-II. All rights reserved.
// Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using Launcher.Models;
using Launcher.ViewModels;

namespace Launcher.Services
{
    public class JsonDefinitionLoader
    {
        public static ScriptData LoadFromJson(string jsonPath, out WizardBranding branding)
        {
            if (!File.Exists(jsonPath))
            {
                throw new FileNotFoundException("JSON file not found.", jsonPath);
            }

            // The engine's own reader (2.0): nested values survive, unknown keys are ignored, bad JSON names its position.
            UIDefinitionJson definition = DefinitionReader.ReadFile(jsonPath);

            if (definition == null)
            {
                throw new InvalidOperationException("Failed to deserialize JSON");
            }
            return FromDefinition(definition, out branding);
        }

        /// <summary>The page list and branding of a definition that is already an object (read from a file, or handed
        /// over in-process by an app's script).</summary>
        public static ScriptData FromDefinition(UIDefinitionJson definition, out WizardBranding branding)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            var scriptData = new ScriptData();
            branding = MapBranding(definition);
            scriptData.Branding = branding; // Store branding in ScriptData for later access
            scriptData.SidebarHeaderIconOrientation = branding != null ? branding.SidebarHeaderIconOrientation : "Left";
            scriptData.WizardSteps = MapSteps(definition);
            if (definition.Backend != null) scriptData.Backend = definition.Backend.Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
            // A sealed project: set before anything is built, so every later load from disk is held to its hash.
            TrustPolicy.SetIntegrity(definition.Integrity);

            return scriptData;
        }

        private static WizardBranding MapBranding(UIDefinitionJson definition)
        {
            var branding = new WizardBranding
            {
                WindowTitleText = definition.Title ?? "PoshUI",
                Theme = "Auto"
            };

            if (definition.Branding != null)
            {
                branding.WindowTitleText = definition.Branding.WindowTitleText ?? definition.Title ?? "PoshUI";
                branding.WindowTitleIcon = definition.Branding.WindowTitleIcon;
                branding.HideTitleBar = definition.Branding.HideTitleBar;
                branding.SidebarHeaderText = definition.Branding.SidebarHeaderText;
                branding.SidebarHeaderIcon = definition.Branding.SidebarHeaderIcon ?? definition.Branding.SidebarHeaderIconPath;
                branding.SidebarHeaderIconOrientation = definition.Branding.SidebarHeaderIconOrientation ?? "Left";
                branding.Theme = definition.Branding.Theme ?? "Auto";
                branding.Look = definition.Branding.Look;
                branding.ThemeOverrides = definition.Branding.ThemeOverrides;
                branding.ThemeOverridesLight = definition.Branding.ThemeOverridesLight;
                branding.ThemeOverridesDark = definition.Branding.ThemeOverridesDark;
                branding.ThemeColorMap = definition.Branding.ThemeColorMap;
                branding.ThemeColorMapMode = definition.Branding.ThemeColorMapMode;
                branding.ThemeColorMapKeepGlow = definition.Branding.ThemeColorMapKeepGlow;
                branding.DisableAnimations = definition.Branding.DisableAnimations;
                branding.OriginalScriptName = definition.Branding.OriginalScriptName;
                branding.OriginalScriptPath = definition.Branding.OriginalScriptPath;
                branding.Navigation = definition.Branding.Navigation;
                branding.GridColumns = definition.Branding.GridColumns;
                branding.WindowWidth = definition.Branding.WindowWidth;
                branding.WindowHeight = definition.Branding.WindowHeight;
                branding.WindowMinWidth = definition.Branding.WindowMinWidth;
                branding.WindowMinHeight = definition.Branding.WindowMinHeight;
            }

            return branding;
        }

        private static List<WizardStep> MapSteps(UIDefinitionJson definition)
        {
            var steps = new List<WizardStep>();
            if (definition.Steps == null) return steps;

            int order = 0;
            foreach (var stepJson in definition.Steps)
            {
                // One page type since 2.0: Canvas. Any other type shows as an error page rather than a blank one.
                var stepType = stepJson.Type ?? "Canvas";
                bool canvas = stepType.Equals("Canvas", StringComparison.OrdinalIgnoreCase);
                if (!canvas)
                    LoggingService.Warn($"Step '{stepJson.Title}' has type '{stepType}', which this engine does not render (2.0 renders Canvas pages only).", component: "JsonDefinitionLoader");

                steps.Add(new WizardStep
                {
                    Title = stepJson.Title ?? "",
                    Description = stepJson.Description ?? "",
                    Order = stepJson.Order > 0 ? stepJson.Order : ++order,
                    PageType = canvas ? "Canvas" : "Error",
                    IconPath = stepJson.Icon,
                    Hidden = stepJson.Hidden, Parent = stepJson.Parent,
                    Parameters = new List<ParameterInfo>(),
                    // The raw control definitions go straight through; CanvasView renders them via CanvasControlFactory.
                    Controls = (System.Collections.IList)stepJson.Controls,
                    // The page-layout root (Dock/Grid/Stack); null or empty keeps absolute free-form placement.
                    PageLayout = stepJson.Layout,
                    PageColumns = stepJson.Columns,
                    PageColumnWidths = stepJson.ColumnWidths,
                    PageSpacing = stepJson.Spacing,
                    PagePadding = stepJson.Padding
                });
            }

            return steps.OrderBy(s => s.Order).ToList();
        }


    }
}
