// Copyright (c) 2025 Kanders-II. All rights reserved.
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Management.Automation;
using Launcher.Models;

namespace Launcher.Services
{
    /// <summary>
    /// Turns a definition - JSON text from a file, or the live object tree a script built (app mode) - into the
    /// engine's models. Replaces DataContractJsonSerializer (2.0): that reader could not carry a nested value, so
    /// rows, nodes and series travelled as JSON strings inside strings. Here a control's Properties keep whatever
    /// shape the author gave them (dictionaries, lists, scalars), unknown keys are ignored so an older definition
    /// still loads, and every scalar is read tolerantly (a number as text, a bool as "true", an int as 3.0).
    /// </summary>
    public static class DefinitionReader
    {
        public static UIDefinitionJson ReadFile(string path)
        {
            return Read(File.ReadAllText(path, Encoding.UTF8));
        }

        public static UIDefinitionJson Read(string json)
        {
            var def = FromObject(MiniJson.Parse(json));
            if (def == null) throw new FormatException("The definition is not a JSON object.");
            return def;
        }

        /// <summary>A definition handed over as objects: MiniJson's dictionaries, or PowerShell's hashtables,
        /// ordered dictionaries, lists and PSCustomObjects straight from the script.</summary>
        public static UIDefinitionJson FromObject(object definition)
        {
            var d = AsDict(definition);
            if (d == null) return null;
            var def = new UIDefinitionJson
            {
                Title = S(d, "Title"), Description = S(d, "Description"), Template = S(d, "Template"), Theme = S(d, "Theme"),
                AllowCancel = B(d, "AllowCancel", true), GridColumns = I(d, "GridColumns", 2),
                Branding = MapBranding(Get(d, "Branding")), Steps = new List<UIStepJson>(),
                Backend = StrList(Get(d, "Backend")) ?? new List<string>(),
                Integrity = StrDict(Get(d, "Integrity")),
            };
            foreach (var s in AsList(Get(d, "Steps"))) { var st = MapStep(s); if (st != null) def.Steps.Add(st); }
            return def;
        }

        private static UIBrandingJson MapBranding(object o)
        {
            var d = AsDict(o);
            if (d == null) return null;
            return new UIBrandingJson
            {
                WindowTitleText = S(d, "WindowTitleText"), HideTitleBar = B(d, "HideTitleBar", false), WindowTitleIcon = S(d, "WindowTitleIcon"),
                SidebarHeaderText = S(d, "SidebarHeaderText"), SidebarHeaderIcon = S(d, "SidebarHeaderIcon"), SidebarHeaderIconPath = S(d, "SidebarHeaderIconPath"),
                SidebarHeaderIconOrientation = S(d, "SidebarHeaderIconOrientation"), Theme = S(d, "Theme"), Look = S(d, "Look"),
                ThemeOverrides = StrDict(Get(d, "ThemeOverrides")), ThemeOverridesLight = StrDict(Get(d, "ThemeOverridesLight")), ThemeOverridesDark = StrDict(Get(d, "ThemeOverridesDark")),
                ThemeColorMap = StrDict(Get(d, "ThemeColorMap")), ThemeColorMapMode = S(d, "ThemeColorMapMode"), ThemeColorMapKeepGlow = B(d, "ThemeColorMapKeepGlow", false),
                DisableAnimations = B(d, "DisableAnimations", false), OriginalScriptName = S(d, "OriginalScriptName"), OriginalScriptPath = S(d, "OriginalScriptPath"),
                Navigation = S(d, "Navigation"), WindowWidth = D(d, "WindowWidth", 0), WindowHeight = D(d, "WindowHeight", 0),
                WindowMinWidth = D(d, "WindowMinWidth", 0), WindowMinHeight = D(d, "WindowMinHeight", 0), GridColumns = I(d, "GridColumns", 0),
            };
        }

        public static UIStepJson MapStep(object o)
        {
            var d = AsDict(o);
            if (d == null) return null;
            var st = new UIStepJson
            {
                Name = S(d, "Name"), Title = S(d, "Title"), Description = S(d, "Description"), Order = I(d, "Order", 0), Type = S(d, "Type"), Icon = S(d, "Icon"), Hidden = B(d, "Hidden", false), Parent = S(d, "Parent"),
                Layout = S(d, "Layout"), Columns = I(d, "Columns", 0), ColumnWidths = S(d, "ColumnWidths"), Spacing = D(d, "Spacing", 0), Padding = S(d, "Padding"),
                Controls = new List<UIControlJson>(),
            };
            foreach (var c in AsList(Get(d, "Controls"))) { var cj = MapControl(c); if (cj != null) st.Controls.Add(cj); }
            return st;
        }

        /// <summary>One control: a dictionary, or JSON text (a secondary window's content as an older module wrote it).</summary>
        public static UIControlJson MapControl(object o)
        {
            var text = o as string;
            if (text != null) { if (string.IsNullOrWhiteSpace(text)) return null; o = MiniJson.Parse(text); }
            var d = AsDict(o);
            if (d == null) return null;
            var c = new UIControlJson
            {
                Name = S(d, "Name"), Type = S(d, "Type"), Label = S(d, "Label"), Default = Unwrap(Get(d, "Default")),
                Width = D(d, "Width", 0), Height = D(d, "Height", 0), X = D(d, "X", 0), Y = D(d, "Y", 0), ZIndex = I(d, "ZIndex", 0),
                Choices = StrList(Get(d, "Choices")), Action = S(d, "Action"), Async = B(d, "Async", false), OnChange = S(d, "OnChange"), Tooltip = S(d, "Tooltip"),
                Visible = NB(d, "Visible"), Enabled = NB(d, "Enabled"), XamlActions = StrDict(Get(d, "XamlActions")),
                Properties = Props(Get(d, "Properties")),
            };
            var children = AsList(Get(d, "Children"));
            if (children.Count > 0)
            {
                c.Children = new List<UIControlJson>();
                foreach (var ch in children) { var cj = MapControl(ch); if (cj != null) c.Children.Add(cj); }
            }
            return c;
        }

        /// <summary>The steps of an engine-native workflow: a list of dictionaries (keys case-insensitive), or JSON text.</summary>
        public static List<UIWorkflowStepJson> MapWorkflowSteps(object o)
        {
            var list = new List<UIWorkflowStepJson>();
            var text = o as string;
            if (text != null) { if (string.IsNullOrWhiteSpace(text)) return list; o = MiniJson.Parse(text); }
            foreach (var item in AsList(o))
            {
                var d = AsDict(item);
                if (d == null) continue;
                list.Add(new UIWorkflowStepJson
                {
                    Name = S(d, "Name"), Detail = S(d, "Detail"), Script = S(d, "Script"), ExpectedSeconds = I(d, "ExpectedSeconds", 0),
                    Retry = I(d, "Retry", 0), TimeoutSeconds = I(d, "TimeoutSeconds", 0), SkipWhen = S(d, "SkipWhen"),
                });
            }
            return list;
        }

        /// <summary>A deep copy through the object form (the designer patches a copy and keeps the original to diff against).</summary>
        public static UIDefinitionJson Clone(UIDefinitionJson def)
        {
            return def == null ? null : FromObject(ToObject(def));
        }

        public static string Serialize(UIDefinitionJson def) { return MiniJson.Serialize(ToObject(def)); }

        // ── model -> objects (the reverse map, for Clone and for writing) ────────────

        public static Dictionary<string, object> ToObject(UIDefinitionJson def)
        {
            var d = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
            {
                { "Title", def.Title }, { "Description", def.Description }, { "Template", def.Template }, { "Theme", def.Theme },
                { "AllowCancel", def.AllowCancel }, { "GridColumns", def.GridColumns },
            };
            if (def.Branding != null) d["Branding"] = ToObject(def.Branding);
            if (def.Backend != null && def.Backend.Count > 0) d["Backend"] = new List<object>(def.Backend);
            if (def.Integrity != null && def.Integrity.Count > 0)
            {
                var hashes = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                foreach (var kv in def.Integrity) hashes[kv.Key] = kv.Value;
                d["Integrity"] = hashes;
            }
            var steps = new List<object>();
            if (def.Steps != null) foreach (var s in def.Steps) steps.Add(ToObject(s));
            d["Steps"] = steps;
            return d;
        }

        private static Dictionary<string, object> ToObject(UIBrandingJson b)
        {
            return new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
            {
                { "WindowTitleText", b.WindowTitleText }, { "HideTitleBar", b.HideTitleBar }, { "WindowTitleIcon", b.WindowTitleIcon },
                { "SidebarHeaderText", b.SidebarHeaderText }, { "SidebarHeaderIcon", b.SidebarHeaderIcon }, { "SidebarHeaderIconPath", b.SidebarHeaderIconPath },
                { "SidebarHeaderIconOrientation", b.SidebarHeaderIconOrientation }, { "Theme", b.Theme }, { "Look", b.Look },
                { "ThemeOverrides", b.ThemeOverrides }, { "ThemeOverridesLight", b.ThemeOverridesLight }, { "ThemeOverridesDark", b.ThemeOverridesDark },
                { "ThemeColorMap", b.ThemeColorMap }, { "ThemeColorMapMode", b.ThemeColorMapMode }, { "ThemeColorMapKeepGlow", b.ThemeColorMapKeepGlow },
                { "DisableAnimations", b.DisableAnimations }, { "OriginalScriptName", b.OriginalScriptName }, { "OriginalScriptPath", b.OriginalScriptPath },
                { "Navigation", b.Navigation }, { "WindowWidth", b.WindowWidth }, { "WindowHeight", b.WindowHeight },
                { "WindowMinWidth", b.WindowMinWidth }, { "WindowMinHeight", b.WindowMinHeight }, { "GridColumns", b.GridColumns },
            };
        }

        public static Dictionary<string, object> ToObject(UIStepJson s)
        {
            var d = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
            {
                { "Name", s.Name }, { "Title", s.Title }, { "Description", s.Description }, { "Order", s.Order }, { "Type", s.Type }, { "Icon", s.Icon }, { "Hidden", s.Hidden }, { "Parent", s.Parent },
                { "Layout", s.Layout }, { "Columns", s.Columns }, { "ColumnWidths", s.ColumnWidths }, { "Spacing", s.Spacing }, { "Padding", s.Padding },
            };
            var controls = new List<object>();
            if (s.Controls != null) foreach (var c in s.Controls) controls.Add(ToObject(c));
            d["Controls"] = controls;
            return d;
        }

        public static Dictionary<string, object> ToObject(UIControlJson c)
        {
            var d = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
            {
                { "Name", c.Name }, { "Type", c.Type }, { "Label", c.Label }, { "Default", c.Default },
                { "Width", c.Width }, { "Height", c.Height }, { "X", c.X }, { "Y", c.Y }, { "ZIndex", c.ZIndex },
                { "Choices", c.Choices }, { "Action", c.Action }, { "Async", c.Async }, { "OnChange", c.OnChange }, { "Tooltip", c.Tooltip },
                { "Visible", c.Visible }, { "Enabled", c.Enabled }, { "XamlActions", c.XamlActions },
                { "Properties", c.Properties != null ? CopyProps(c.Properties) : null },
            };
            if (c.Children != null)
            {
                var children = new List<object>();
                foreach (var ch in c.Children) children.Add(ToObject(ch));
                d["Children"] = children;
            }
            return d;
        }

        private static Dictionary<string, object> CopyProps(Dictionary<string, object> p)
        {
            var d = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in p) d[kv.Key] = Unwrap(kv.Value);
            return d;
        }

        // ── the tolerant readers ─────────────────────────────────────────────────────

        /// <summary>The nested shape, normalised: dictionaries become case-insensitive Dictionary&lt;string,object&gt;
        /// (keys as written), lists become List&lt;object&gt;, PSObjects are unwrapped, scalars stay what they are.</summary>
        private static object Unwrap(object v)
        {
            var pso = v as PSObject;
            if (pso != null)
            {
                if (pso.BaseObject is PSCustomObject)
                {
                    var d = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                    foreach (var p in pso.Properties) d[p.Name] = Unwrap(p.Value);
                    return d;
                }
                v = pso.BaseObject;
            }
            if (v == null || v is string) return v;
            var dict = v as IDictionary;
            if (dict != null)
            {
                var d = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                foreach (DictionaryEntry e in dict) d[e.Key == null ? "" : e.Key.ToString()] = Unwrap(e.Value);
                return d;
            }
            if (v is IEnumerable && !(v is string))
            {
                var l = new List<object>();
                foreach (var item in (IEnumerable)v) l.Add(Unwrap(item));
                return l;
            }
            return v;
        }

        private static IDictionary AsDict(object o)
        {
            var u = Unwrap(o);
            return u as IDictionary;
        }

        private static List<object> AsList(object o)
        {
            var u = Unwrap(o);
            var l = u as List<object>;
            if (l != null) return l;
            if (u == null) return new List<object>();
            return new List<object> { u };   // one item written without the list around it
        }

        private static object Get(IDictionary d, string key)
        {
            if (d == null) return null;
            if (d.Contains(key)) return d[key];
            foreach (DictionaryEntry e in d)
                if (e.Key != null && string.Equals(e.Key.ToString(), key, StringComparison.OrdinalIgnoreCase)) return e.Value;
            return null;
        }

        private static Dictionary<string, object> Props(object o)
        {
            var u = Unwrap(o) as Dictionary<string, object>;
            return u;   // already case-insensitive, nested values kept
        }

        private static string S(IDictionary d, string key)
        {
            var v = Unwrap(Get(d, key));
            if (v == null) return null;
            if (v is string) return (string)v;
            if (v is bool) return (bool)v ? "True" : "False";
            if (v is IFormattable) return ((IFormattable)v).ToString(null, CultureInfo.InvariantCulture);
            return v.ToString();
        }

        private static bool B(IDictionary d, string key, bool dflt)
        {
            var v = NB(d, key);
            return v.HasValue ? v.Value : dflt;
        }

        private static bool? NB(IDictionary d, string key)
        {
            var v = Unwrap(Get(d, key));
            if (v == null) return null;
            if (v is bool) return (bool)v;
            var s = v as string;
            if (s != null)
            {
                if (s.Equals("true", StringComparison.OrdinalIgnoreCase) || s == "1") return true;
                if (s.Equals("false", StringComparison.OrdinalIgnoreCase) || s == "0" || s.Length == 0) return false;
                return null;
            }
            if (v is IConvertible)
            {
                try { return Convert.ToDouble(v, CultureInfo.InvariantCulture) != 0; } catch { return null; }
            }
            return null;
        }

        private static double D(IDictionary d, string key, double dflt)
        {
            var v = Unwrap(Get(d, key));
            if (v == null) return dflt;
            if (v is double) return (double)v;
            var s = v as string;
            double parsed;
            if (s != null) return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed) ? parsed : dflt;
            if (v is bool) return (bool)v ? 1 : 0;
            if (v is IConvertible)
            {
                try { return Convert.ToDouble(v, CultureInfo.InvariantCulture); } catch { return dflt; }
            }
            return dflt;
        }

        private static int I(IDictionary d, string key, int dflt)
        {
            var v = D(d, key, double.NaN);
            if (double.IsNaN(v) || double.IsInfinity(v)) return dflt;
            return (int)Math.Round(v);
        }

        private static List<string> StrList(object o)
        {
            var u = Unwrap(o);
            if (u == null) return null;
            var list = new List<string>();
            var s = u as string;
            if (s != null) { list.Add(s); return list; }
            var l = u as IEnumerable;
            if (l == null) { list.Add(Str(u)); return list; }
            foreach (var item in l) { var x = Unwrap(item); if (x != null) list.Add(Str(x)); }
            return list;
        }

        private static Dictionary<string, string> StrDict(object o)
        {
            var u = Unwrap(o) as IDictionary;
            if (u == null) return null;
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (DictionaryEntry e in u) { var x = Unwrap(e.Value); d[e.Key == null ? "" : e.Key.ToString()] = x == null ? null : Str(x); }
            return d;
        }

        private static string Str(object v)
        {
            if (v is bool) return (bool)v ? "True" : "False";
            if (v is IFormattable) return ((IFormattable)v).ToString(null, CultureInfo.InvariantCulture);
            return v.ToString();
        }
    }
}
