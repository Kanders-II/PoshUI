// Copyright (c) 2025 Kanders-II. All rights reserved.
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
using System;
using System.IO;
using System.Reflection;

namespace Launcher.Services
{
    public enum TrustLevel { Default, Strict }

    /// <summary>
    /// What the engine lets a definition do (2.0). The trust boundary is whoever runs the script: a definition
    /// is the script's own output, so by default the engine renders what it is given and only logs what looks
    /// risky. Strict trust - POSHUI_TRUST=strict, or "Trust": "Strict" in an app's settings, and either one is
    /// enough - is for an app whose definition or islands may come from elsewhere: it refuses island markup
    /// that can run code, keeps island and markdown -Path reads inside the app folder, turns the reflection
    /// fallback of Set-UICanvasProperty off, and audits an unsigned engine.
    /// </summary>
    public static class TrustPolicy
    {
        public static TrustLevel Level { get; private set; }
        /// <summary>App mode: the app's folder (with a trailing separator); null otherwise.</summary>
        public static string AppRoot { get; private set; }
        public static bool IsStrict { get { return Level == TrustLevel.Strict; } }
        /// <summary>Set-UICanvasProperty may set any public CLR property by name at default trust only.</summary>
        public static bool AllowReflectionProperties { get { return !IsStrict; } }

        /// <summary>Called once at startup (normal mode: nulls; app mode: the settings' Trust and the app folder).
        /// The environment can tighten the level, never loosen it.</summary>
        public static void Configure(string configured, string appRoot)
        {
            string env = Environment.GetEnvironmentVariable("POSHUI_TRUST");
            Level = IsStrictWord(env) || IsStrictWord(configured) ? TrustLevel.Strict : TrustLevel.Default;
            AppRoot = null;
            if (!string.IsNullOrWhiteSpace(appRoot))
            {
                try { AppRoot = Path.GetFullPath(appRoot).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar; } catch { }
            }
            LoggingService.Info("Trust level: " + Level + (AppRoot != null ? " (app root " + AppRoot + ")" : ""), component: "TrustPolicy");
        }

        private static bool IsStrictWord(string s) { return !string.IsNullOrWhiteSpace(s) && string.Equals(s.Trim(), "strict", StringComparison.OrdinalIgnoreCase); }

        // XAML that can reach code: inline code, a provider that calls any method of any type, a CLR namespace
        // import (the way to name such a type), a factory method, a static member. Case-sensitive like XML.
        private static readonly string[] IslandMarkers = { "x:Code", "ObjectDataProvider", "clr-namespace:", "x:FactoryMethod", "x:Static" };

        /// <summary>The first risky construct in island markup, or null when there is none.</summary>
        public static string CheckIslandMarkup(string markup)
        {
            if (string.IsNullOrEmpty(markup)) return null;
            foreach (var m in IslandMarkers)
                if (markup.IndexOf(m, StringComparison.Ordinal) >= 0) return m;
            return null;
        }

        /// <summary>At strict trust in app mode, a file the definition names must be inside the app folder.</summary>
        public static bool IsPathAllowed(string path, out string reason)
        {
            reason = null;
            if (!IsStrict || AppRoot == null || string.IsNullOrWhiteSpace(path)) return true;
            try
            {
                string full = Path.GetFullPath(path);
                if (full.StartsWith(AppRoot, StringComparison.OrdinalIgnoreCase)) return true;
                reason = "'" + path + "' is outside the app folder (strict trust)";
                return false;
            }
            catch (Exception ex) { reason = "'" + path + "': " + ex.Message; return false; }
        }

        /// <summary>
        /// The engine's own Authenticode signature, checked once at startup. Nothing happens when the signature
        /// mode is Disabled (the debug default) at default trust. Otherwise an invalid or missing signature is
        /// logged; strict trust audits it too; POSHUI_SIGNATURE_MODE=Enforce refuses to start (returns false).
        /// </summary>
        public static bool VerifyEngine()
        {
            var mode = SignatureValidator.CurrentMode;
            if (mode == SignatureValidator.VerificationMode.Disabled && !IsStrict)
            {
                LoggingService.Info("Engine signature check: disabled", component: "TrustPolicy");
                return true;
            }
            string exe;
            try { exe = Assembly.GetExecutingAssembly().Location; }
            catch (Exception ex) { LoggingService.Warn("Engine signature check skipped: " + ex.Message, component: "TrustPolicy"); return true; }
            string error;
            if (SignatureValidator.VerifySignature(exe, out error))
            {
                LoggingService.Info("Engine signature check: valid (" + exe + ")", component: "TrustPolicy");
                return true;
            }
            string msg = "Engine signature check: " + (error ?? "invalid") + " (" + exe + ")";
            if (mode == SignatureValidator.VerificationMode.Enforce)
            {
                LoggingService.Error(msg + " - refusing to start (POSHUI_SIGNATURE_MODE=Enforce)", component: "TrustPolicy");
                AuditLogger.LogSecurityViolation("Unsigned engine - start refused", msg);
                return false;
            }
            LoggingService.Warn(msg, component: "TrustPolicy");
            if (IsStrict) AuditLogger.LogSecurityViolation("Unsigned engine (strict trust)", msg);
            return true;
        }
    }
}
