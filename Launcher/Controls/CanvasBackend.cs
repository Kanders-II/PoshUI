// Copyright (c) 2025 Kanders-II. All rights reserved.
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management.Automation;
using System.Text;
using System.Threading.Tasks;
using Launcher.Services;

namespace Launcher.Controls
{
    /// <summary>
    /// New-PoshUICanvas -Backend (2.0): the app's own functions, loaded into every runspace an action runs in, so an
    /// action calls them like any command instead of baking paths and dot-sources into generated code.
    ///
    ///   * The action runspace loads them once, as the first thing through the gate: an action, a -Refresh tick or a
    ///     state watcher that arrives earlier waits for the load and then finds the functions.
    ///   * Each -Async job and an -Engine workflow load them after the runtime cmdlets, in their own runspace.
    ///   * A .ps1 is dot-sourced (its functions and variables land in the runspace's global scope, $PSScriptRoot is
    ///     its own folder); a .psm1/.psd1 is imported. A file that fails to load is logged and toasted; the actions
    ///     still run, without it.
    ///   * Strict trust refuses a file outside the app folder, as it does any other path the definition names.
    /// </summary>
    public partial class CanvasBridge
    {
        /// <summary>The script that loads the backend files; empty when there are none. Prepended (after Bootstrap) to
        /// every runspace that runs actions.</summary>
        internal string BackendPreamble { get; private set; } = "";

        /// <summary>Called by the host once, right after the bridge is made and before any page is built.</summary>
        public void LoadBackend(IEnumerable<string> files)
        {
            var list = new List<string>();
            foreach (var f in files ?? Enumerable.Empty<string>())
            {
                if (string.IsNullOrWhiteSpace(f)) continue;
                string reason;
                if (!TrustPolicy.IsPathAllowed(f, out reason))
                {
                    LoggingService.Warn("Backend refused: " + reason, component: "CanvasBridge");
                    AuditLogger.LogSecurityViolation("Backend file refused", reason);
                    _ui.BeginInvoke((Action)(() => { try { Toast("Backend refused: " + reason, "error", 6000); } catch { } }));
                    continue;
                }
                list.Add(f);
            }
            // Jobs and workflows load quietly: a file that fails was already reported once, here, by the gated load,
            // and must not make every later job fail with the same toast.
            BackendPreamble = MakeBackendPreamble(list, false);
            if (BackendPreamble.Length == 0 || _runspace == null) return;
            LoggingService.Info("Backend: " + string.Join(", ", list), component: "CanvasBridge");

            // Take the gate HERE, on the caller's thread, so nothing queued after this call can run first.
            _gate.Wait();
            var script = MakeBackendPreamble(list, true);
            Task.Run(() =>
            {
                var errors = new List<string>();
                try
                {
                    using (var ps = PowerShell.Create())
                    {
                        ps.Runspace = _runspace;
                        ps.AddScript(script);
                        ps.Invoke();
                        foreach (var e in ps.Streams.Error) errors.Add(e.ToString());
                    }
                }
                catch (Exception ex) { errors.Add(ex.Message); }
                finally { _gate.Release(); }
                foreach (var e in errors) LoggingService.Warn("[backend] " + e, component: "CanvasBridge");
                if (errors.Count > 0 && !_disposed) { try { Toast(errors[0], "error", 8000); } catch { } }
                else LoggingService.Info("Backend loaded", component: "CanvasBridge");
            });
        }

        /// <summary>The PowerShell that loads the files. Each path is a single-quoted literal; each load is in its own
        /// try so one bad file does not keep the others out. A failure is one record naming the file: an error when
        /// <paramref name="report"/> (the gated load, which toasts it), else a warning (jobs, which carry on).</summary>
        public static string MakeBackendPreamble(IEnumerable<string> files, bool report)
        {
            var sb = new StringBuilder();
            foreach (var f in files ?? Enumerable.Empty<string>())
            {
                if (string.IsNullOrWhiteSpace(f)) continue;
                var q = "'" + f.Replace("'", "''") + "'";
                var name = "'" + Path.GetFileName(f).Replace("'", "''") + "'";
                var ext = (Path.GetExtension(f) ?? "").ToLowerInvariant();
                var load = ext == ".psm1" || ext == ".psd1"
                    ? "Import-Module -Name " + q + " -Force -DisableNameChecking -ErrorAction Stop"
                    : ". " + q;
                // A sealed project: the file is opened so nothing can write to it, held to its hash, and loaded
                // while it is still held. A file the seal does not name is not loaded at all.
                string hash, why;
                if (!TrustPolicy.TryGetExpectedHash(f, out hash, out why)) load = "throw '" + (why ?? "").Replace("'", "''") + "'";
                else if (hash != null) load = "$__held = __PoshUIOpenVerified " + q + " '" + hash + "'; try { " + load + " } finally { $__held.Dispose() }";
                sb.Append("try { ").Append(load).Append(" } catch { ").Append(report ? "Write-Error" : "Write-Warning")
                  .Append(" -Message (\"Backend '{0}' did not load: {1}\" -f ").Append(name).Append(", $_.Exception.Message) }\n");
            }
            return sb.ToString();
        }
    }
}
