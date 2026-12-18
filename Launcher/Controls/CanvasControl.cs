// Copyright (c) 2025 Kanders-II. All rights reserved.
// Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Windows;
using Launcher.Models;

namespace Launcher.Controls
{
    /// <summary>A built canvas control: its WPF element plus value get/set hooks and its definition.
    /// The CanvasBridge registers these by Name so in-app scriptblocks can read/update them.</summary>
    public class CanvasControl
    {
        public FrameworkElement Element;
        public string Name;
        public UIControlJson Def;
        public Func<object> GetValue;
        public Action<object> SetValue;
        public readonly List<CanvasControl> Children = new List<CanvasControl>();
        /// <summary>Events of this element already hooked for Register-UIAction (project mode), so a second
        /// registration of the same event does not hook it twice. Null until the first hook.</summary>
        public HashSet<string> Hooked;

        // ── Engine-native Workflow control (Type="Workflow", headless) ──
        // BuildWorkflow builds this WorkflowViewModel from the step list but renders nothing; the module (-Engine)
        // renders the visible step cards/header/run button. The bridge's StartWorkflow hosts a WorkflowExecutor
        // over the VM (its own runspace) and mirrors task state onto the named cards. ExpectedSeconds drive the
        // weighted gauge % at step boundaries.
        public Launcher.ViewModels.WorkflowViewModel Workflow;
        public System.Collections.Generic.List<int> WorkflowExpectedSeconds;
    }

    /// <summary>One item of a templated list (project mode): a PowerShell hashtable or object turned into something a
    /// DataTemplate binds by name - {Binding Name} and {Binding [Name]} both work, at any depth, and a field the
    /// item does not have is empty instead of a binding error. Field names are not case sensitive. Back in a
    /// script (a list's selected item) it reads the same way: $row.Name or $row['Name'].</summary>
    public sealed class CanvasRow : System.Dynamic.DynamicObject, System.ComponentModel.INotifyPropertyChanged
    {
        private readonly Dictionary<string, object> _fields = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        public event System.ComponentModel.PropertyChangedEventHandler PropertyChanged;

        public object this[string key]
        {
            get { object v; return key != null && _fields.TryGetValue(key, out v) ? v : null; }
            set
            {
                _fields[key ?? ""] = value;
                var h = PropertyChanged;
                if (h != null) { h(this, new System.ComponentModel.PropertyChangedEventArgs(key)); h(this, new System.ComponentModel.PropertyChangedEventArgs("Item[]")); }
            }
        }

        public override bool TryGetMember(System.Dynamic.GetMemberBinder binder, out object result) { result = this[binder.Name]; return true; }
        public override bool TrySetMember(System.Dynamic.SetMemberBinder binder, object value) { this[binder.Name] = value; return true; }
        public override IEnumerable<string> GetDynamicMemberNames() { return _fields.Keys; }

        /// <summary>What a list with no template would show, and what a search box matches: the usual naming field.</summary>
        public override string ToString()
        {
            foreach (var k in new[] { "Name", "Title", "Text", "Label" })
            {
                object v;
                if (_fields.TryGetValue(k, out v) && v != null) return v.ToString();
            }
            return "";
        }

        /// <summary>A collection from a script as a list of rows; a scalar, a string or null comes back unchanged.</summary>
        public static object ListFrom(object value)
        {
            var wrap = value as System.Management.Automation.PSObject;
            if (wrap != null && !(wrap.BaseObject is System.Management.Automation.PSCustomObject)) value = wrap.BaseObject;
            if (value == null || value is string) return value;
            if (value is System.Collections.IDictionary || value is System.Management.Automation.PSObject) return new List<object> { From(value, 0) };
            var en = value as System.Collections.IEnumerable;
            if (en == null) return value;
            var list = new List<object>();
            foreach (var o in en) list.Add(From(o, 0));
            return list;
        }

        private static object From(object o, int depth)
        {
            if (o == null || depth > 16) return o;
            var w = o as System.Management.Automation.PSObject;
            if (w != null)
            {
                if (w.BaseObject is System.Management.Automation.PSCustomObject)
                {
                    var row = new CanvasRow();
                    foreach (var p in w.Properties) { object pv = null; try { pv = p.Value; } catch { } row._fields[p.Name] = From(pv, depth + 1); }
                    return row;
                }
                o = w.BaseObject;
            }
            if (o is string || o is ValueType) return o;
            var d = o as System.Collections.IDictionary;
            if (d != null)
            {
                var row = new CanvasRow();
                foreach (System.Collections.DictionaryEntry e in d) if (e.Key != null) row._fields[e.Key.ToString()] = From(e.Value, depth + 1);
                return row;
            }
            var en = o as System.Collections.IEnumerable;
            if (en != null)
            {
                var list = new List<object>();
                foreach (var x in en) list.Add(From(x, depth + 1));
                return list;
            }
            return o;   // a .NET object binds by its own properties
        }
    }
}
