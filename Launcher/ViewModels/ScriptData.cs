// Copyright (c) 2025 Kanders-II. All rights reserved.
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
using System.Collections.Generic;
using Launcher.Services; // Assuming WizardStep is in Launcher.Services

namespace Launcher.ViewModels
{
    public class ScriptData
    {
        public List<WizardStep> WizardSteps { get; set; } = new List<WizardStep>();
        public WizardBranding Branding { get; set; }
        public string SidebarHeaderIconOrientation { get; set; }
        /// <summary>New-PoshUICanvas -Backend: files the bridge loads into every action runspace.</summary>
        public List<string> Backend { get; set; } = new List<string>();
    }
}