// Copyright (c) 2025 Kanders-II. All rights reserved.
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
using System;
using System.Collections.Generic;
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

        // ── island markup ────────────────────────────────────────────────────────────
        // One rule set for every door markup comes through: the engine at strict trust (and its default-trust warning),
        // the designer's XAML import, and design packs. Markup that can reach code or load something is refused: inline
        // code, a provider that calls any method of any type or loads XML, a CLR namespace mapping (the way to name any
        // type), a factory method, a static member, x:Class and its kin, a control that navigates, a ResourceDictionary
        // with a Source, a DTD, a processing instruction. The text is checked first, then the XML, so a renamed prefix
        // hides nothing.

        private const string PresentationNs = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        private const string XamlNs = "http://schemas.microsoft.com/winfx/2006/xaml";
        private static readonly string[] ForbiddenText = { "x:Code", "ObjectDataProvider", "clr-namespace:", "x:FactoryMethod", "x:Static" };
        private static readonly string[] ForbiddenElements = { "ObjectDataProvider", "XmlDataProvider", "WebBrowser", "Frame" };
        private static readonly string[] ForbiddenXamlNames = { "Code", "FactoryMethod", "Static", "Class", "Subclass", "ClassModifier", "Arguments" };
        private static readonly System.Text.RegularExpressions.Regex SystemMapping = new System.Text.RegularExpressions.Regex(@"^clr-namespace:System;assembly=(mscorlib|System\.Runtime|System\.Private\.CoreLib)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        private static readonly string[] Primitives = { "Boolean", "Double", "Single", "Int32", "Int64", "Int16", "Byte", "Decimal", "Char", "String", "TimeSpan" };
        private static readonly System.Text.RegularExpressions.Regex PlainStaticMember = new System.Text.RegularExpressions.Regex(@"^[A-Za-z_]\w*\.[A-Za-z_]\w*$");
        // System.Windows.Shell, for one thing only: the attached WindowChrome properties a chromeless toolbar needs
        // (shell:WindowChrome.IsHitTestVisibleInChrome="True"). Nothing in it can run code; anything else from it is
        // still refused (a TaskbarItemInfo or a JumpList has no place in an island).
        private static readonly System.Text.RegularExpressions.Regex ShellMapping = new System.Text.RegularExpressions.Regex(@"^clr-namespace:System\.Windows\.Shell;assembly=PresentationFramework$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        private static readonly System.Text.RegularExpressions.Regex ShellMappingText = new System.Text.RegularExpressions.Regex(@"=\s*([""'])\s*clr-namespace:System\.Windows\.Shell;assembly=PresentationFramework\s*\1", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        private static readonly System.Text.RegularExpressions.Regex MarkupExtension = new System.Text.RegularExpressions.Regex(@"\{\s*(\w+:)?\s*(Static|FactoryMethod)\b\s*([^}]*)\}");

        /// <summary>The first risky construct in island markup (its name, e.g. "ObjectDataProvider"), or null when there
        /// is none. Markup that is not well-formed XML has no finding here: the parser reports it.</summary>
        public static string CheckIslandMarkup(string markup)
        {
            string construct;
            var reason = ScanIslandMarkup(markup, false, out construct);
            return reason == null ? null : construct;
        }

        /// <summary>
        /// Why markup is refused ("uses ObjectDataProvider", ...), or null when it passes. <paramref name="construct"/>
        /// names the offending construct, or is null when the markup is not well-formed XML. <paramref name="theme"/>
        /// allows the two things a ResourceDictionary written by XamlWriter needs: the System primitives (s:Double, ...)
        /// through clr-namespace:System, and x:Static on an unprefixed WPF enum member (VerticalAlignment.Center).
        /// </summary>
        public static string ScanIslandMarkup(string markup, bool theme, out string construct)
        {
            construct = null;
            if (string.IsNullOrWhiteSpace(markup)) return null;
            var textOnly = ShellMappingText.Replace(markup, "=\"\"");   // the WindowChrome mapping is judged below, in the XML
            foreach (var f in ForbiddenText)
            {
                if (theme && (f == "clr-namespace:" || f == "x:Static")) continue;   // checked below, member by member
                if (textOnly.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0) { construct = f; return "uses " + f; }
            }
            var xml = markup.TrimStart('﻿');
            if (xml.IndexOf("xmlns", StringComparison.OrdinalIgnoreCase) < 0)
            {
                var m = System.Text.RegularExpressions.Regex.Match(xml, @"<\s*([A-Za-z0-9_.:]+)");
                if (m.Success) xml = xml.Insert(m.Index + m.Length, " xmlns=\"" + PresentationNs + "\" xmlns:x=\"" + XamlNs + "\"");
            }
            var settings = new System.Xml.XmlReaderSettings { DtdProcessing = System.Xml.DtdProcessing.Prohibit, XmlResolver = null, IgnoreComments = true, IgnoreWhitespace = true };
            try
            {
                using (var sr = new StringReader(xml))
                using (var r = System.Xml.XmlReader.Create(sr, settings))
                {
                    while (r.Read())
                    {
                        if (r.NodeType == System.Xml.XmlNodeType.ProcessingInstruction && !string.Equals(r.Name, "xml", StringComparison.OrdinalIgnoreCase)) { construct = "processing instruction"; return "holds a processing instruction"; }
                        if (r.NodeType != System.Xml.XmlNodeType.Element) continue;
                        var local = r.LocalName; var ns = r.NamespaceURI;
                        bool isStatic = ns == XamlNs && local == "Static";
                        if (ns == XamlNs && Array.IndexOf(ForbiddenXamlNames, local) >= 0 && !(theme && isStatic)) { construct = "x:" + local; return "uses x:" + local; }
                        var head = local.Split('.')[0];
                        if (Array.IndexOf(ForbiddenElements, head) >= 0) { construct = head; return "uses " + local; }
                        bool shellChrome = ShellMapping.IsMatch(ns) && (local == "WindowChrome" || local.StartsWith("WindowChrome.", StringComparison.Ordinal));
                        if (ns.StartsWith("clr-namespace:", StringComparison.OrdinalIgnoreCase) && !shellChrome
                            && (!theme || !SystemMapping.IsMatch(ns) || Array.IndexOf(Primitives, local) < 0)) { construct = "clr-namespace:"; return "uses " + r.Name + " from a mapped CLR namespace"; }
                        if (isStatic)
                        {
                            var member = (r.GetAttribute("Member") ?? "").Trim();
                            if (!PlainStaticMember.IsMatch(member)) { construct = "x:Static"; return "uses x:Static " + member + " (only an unprefixed WPF enum member)"; }
                        }
                        if (!r.HasAttributes) continue;
                        bool rd = local == "ResourceDictionary";
                        while (r.MoveToNextAttribute())
                        {
                            if (r.Prefix == "xmlns" || r.Name == "xmlns")
                            {
                                var v = r.Value.Trim();
                                bool clr = v.StartsWith("clr-namespace:", StringComparison.OrdinalIgnoreCase) || v.StartsWith("assembly:", StringComparison.OrdinalIgnoreCase) || v.IndexOf("assembly=", StringComparison.OrdinalIgnoreCase) >= 0;
                                if (clr && !(theme && SystemMapping.IsMatch(v)) && !ShellMapping.IsMatch(v)) { construct = "clr-namespace:"; return "maps a CLR namespace (" + v + ")"; }
                                continue;
                            }
                            if (r.NamespaceURI == XamlNs && Array.IndexOf(ForbiddenXamlNames, r.LocalName) >= 0) { construct = "x:" + r.LocalName; return "uses x:" + r.LocalName; }
                            if (ShellMapping.IsMatch(r.NamespaceURI) && !r.LocalName.StartsWith("WindowChrome.", StringComparison.Ordinal)) { construct = "clr-namespace:"; return "uses " + r.Name + " from System.Windows.Shell (only WindowChrome is allowed)"; }
                            if (r.NamespaceURI.StartsWith("clr-namespace:", StringComparison.OrdinalIgnoreCase) && !ShellMapping.IsMatch(r.NamespaceURI)
                                && !(theme && SystemMapping.IsMatch(r.NamespaceURI))) { construct = "clr-namespace:"; return "uses " + r.Name + " from a mapped CLR namespace"; }
                            if (rd && r.LocalName == "Source") { construct = "ResourceDictionary Source"; return "loads a ResourceDictionary from a Source"; }
                            foreach (System.Text.RegularExpressions.Match sm in MarkupExtension.Matches(r.Value))
                            {
                                if (theme && sm.Groups[2].Value == "Static" && PlainStaticMember.IsMatch(sm.Groups[3].Value.Trim())) continue;
                                construct = "x:" + sm.Groups[2].Value;
                                return "uses an x:" + sm.Groups[2].Value + " markup extension" + (theme ? " on " + sm.Groups[3].Value.Trim() : "");
                            }
                        }
                        r.MoveToElement();
                    }
                }
            }
            catch (System.Xml.XmlException ex) { return "is not well-formed XML: " + ex.Message; }
            return null;
        }

        // ── A sealed project ────────────────────────────────────────────────────────────────────────────────
        // Show-PoshUIProject -RequireSigned checks the project's signed catalog and then sends, with the definition,
        // the SHA-256 of every file the engine will load from disk later (page XAML, page scripts, backend files).
        // The engine holds each load to that hash, so a file changed after the check is refused, not run.
        private static Dictionary<string, string> _integrity;
        private static readonly System.Text.RegularExpressions.Regex Sha256Text = new System.Text.RegularExpressions.Regex("^[0-9A-Fa-f]{64}$");

        /// <summary>True when the definition carries the hashes of a sealed project.</summary>
        public static bool IsSealed { get { return _integrity != null; } }

        /// <summary>The definition's Integrity map (full path -> SHA-256 in hex); null or empty means not sealed.
        /// An entry whose hash is not 64 hex digits is dropped, so its file is refused as not part of the project.</summary>
        public static void SetIntegrity(IDictionary<string, string> hashes)
        {
            if (hashes == null || hashes.Count == 0) { _integrity = null; return; }
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in hashes)
            {
                var h = (kv.Value ?? "").Trim();
                if (!Sha256Text.IsMatch(h)) continue;
                try { d[Path.GetFullPath(kv.Key)] = h.ToUpperInvariant(); } catch { }
            }
            _integrity = d;
            LoggingService.Info("Sealed project: " + d.Count + " file(s) are held to their hash", component: "TrustPolicy");
        }

        /// <summary>The hash a file must have. True with a null hash when the project is not sealed; false, with the
        /// reason, when it is sealed and the file is not one of its files.</summary>
        public static bool TryGetExpectedHash(string path, out string hash, out string reason)
        {
            hash = null; reason = null;
            var map = _integrity;
            if (map == null) return true;
            try { if (map.TryGetValue(Path.GetFullPath(path), out hash)) return true; }
            catch (Exception ex) { reason = "'" + path + "': " + ex.Message; return false; }
            hash = null;
            reason = "'" + path + "' is not part of the sealed project";
            return false;
        }

        /// <summary>SHA-256 in upper-case hex. The CryptoServiceProvider class, so it also works under the FIPS policy.</summary>
        public static string Sha256Hex(byte[] bytes)
        {
            using (var sha = new System.Security.Cryptography.SHA256CryptoServiceProvider())
                return BitConverter.ToString(sha.ComputeHash(bytes ?? new byte[0])).Replace("-", "");
        }

        /// <summary>Reads a text file the definition names. In a sealed project the bytes read must have the sealed
        /// hash, and the text returned is decoded from those same bytes.</summary>
        public static bool ReadVerified(string path, out string text, out string reason)
        {
            text = null;
            string hash;
            if (!TryGetExpectedHash(path, out hash, out reason)) return false;
            byte[] bytes;
            try { bytes = File.ReadAllBytes(path); }
            catch (Exception ex) { reason = "'" + path + "': " + ex.Message; return false; }
            if (hash != null && !string.Equals(Sha256Hex(bytes), hash, StringComparison.OrdinalIgnoreCase))
            {
                reason = "'" + path + "' has changed since the project was sealed";
                return false;
            }
            using (var r = new StreamReader(new MemoryStream(bytes), System.Text.Encoding.UTF8, true)) text = r.ReadToEnd();
            return true;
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
            // SignatureValidator has logged the failure itself; one line here would repeat it.
            if (IsStrict) AuditLogger.LogSecurityViolation("Unsigned engine (strict trust)", msg);
            return true;
        }
    }
}
