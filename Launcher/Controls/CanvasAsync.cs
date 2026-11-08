// Copyright (c) 2025 Kanders-II. All rights reserved.
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
using System;
using System.Collections.Generic;
using System.Management.Automation;
using System.Management.Automation.Runspaces;
using System.Threading;
using System.Threading.Tasks;
using Launcher.Services;

namespace Launcher.Controls
{
    /// <summary>
    /// The async lane (2.0): background jobs beside the gated action runspace.
    ///
    /// The contract, in one place:
    ///   * A job is a scriptblock that travels as TEXT to a fresh STA runspace of its own. It sees none of the
    ///     gated runspace's variables, no closures, no $using:. Results come back only through the runtime
    ///     cmdlets (Set-UICanvasState / Set-UICanvasValue / Set-UICanvasProperty), which marshal to the UI.
    ///   * One job per name: Start-UICanvasAsync -Name, or a control with -Async (its name), refuses a second
    ///     start while the first runs, with a toast. Unnamed jobs get a unique name.
    ///   * Errors never vanish: every error record is logged, and the first one is toasted to the user (a stop
    ///     requested with Stop-UICanvasAsync is not an error).
    ///   * Stop is cooperative: PowerShell's Stop(), which interrupts Start-Sleep and cmdlets but not a native
    ///     process the job started. Closing the window stops every job the same way.
    /// </summary>
    public partial class CanvasBridge
    {
        /// <summary>One running background job.</summary>
        internal sealed class AsyncJob
        {
            public string Name;
            public string Label;
            public DateTime Started;
            public PowerShell Pipeline;
            public CanvasControl Busy;
            public volatile bool Stopping;
        }

        private readonly Dictionary<string, AsyncJob> _asyncJobs = new Dictionary<string, AsyncJob>(StringComparer.OrdinalIgnoreCase);
        private int _asyncSeq;

        /// <summary>Start-UICanvasAsync without a name: a unique job name is made up.</summary>
        public string RunAsync(string script) { return RunAsync(script, null, null, null); }

        /// <summary>
        /// Starts a job and returns its name at once, or null when it did not start (window closing, or a job of
        /// that name is still running). <paramref name="busy"/> is disabled until the job ends.
        /// </summary>
        public string RunAsync(string script, string name, string label, CanvasControl busy)
        {
            if (_disposed || string.IsNullOrWhiteSpace(script)) return null;
            if (string.IsNullOrWhiteSpace(name)) name = "async_" + Interlocked.Increment(ref _asyncSeq);
            if (string.IsNullOrWhiteSpace(label)) label = name;
            var job = new AsyncJob { Name = name, Label = label, Started = DateTime.UtcNow, Busy = busy };
            lock (_asyncJobs)
            {
                if (_asyncJobs.ContainsKey(name))
                {
                    LoggingService.Warn("Async job '" + name + "' is still running; the new start was refused", component: "CanvasBridge");
                    try { Toast("'" + label + "' is still running", "warning", 3000); } catch { }
                    return null;
                }
                _asyncJobs[name] = job;
            }
            if (busy != null && busy.Element != null)
                _ui.Invoke((Action)(() => { busy.Element.IsEnabled = false; }));

            Task.Run(() =>
            {
                Runspace rs = null;
                string firstError = null;
                try
                {
                    rs = RunspaceFactory.CreateRunspace();
                    rs.ApartmentState = ApartmentState.STA;
                    rs.ThreadOptions = PSThreadOptions.ReuseThread;   // the runspace owns its own STA thread (this is an MTA Task thread)
                    rs.Open();
                    rs.SessionStateProxy.SetVariable("__PoshUICanvasBridge", this);
                    rs.SessionStateProxy.SetVariable("__PoshUIAsyncJob", name);
                    using (var ps = PowerShell.Create())
                    {
                        ps.Runspace = rs;
                        ps.AddScript(Bootstrap + "\n" + BackendPreamble + "\n" + script);
                        job.Pipeline = ps;
                        ps.Streams.Error.DataAdded += (s, e) =>
                        {
                            var col = s as PSDataCollection<ErrorRecord>;
                            if (col == null || e.Index >= col.Count) return;
                            var text = col[e.Index].ToString();
                            if (firstError == null) firstError = text;
                            LoggingService.Warn("[async " + name + "] " + text, component: "CanvasBridge");
                        };
                        if (job.Stopping) return;   // stopped before it began
                        ps.Invoke();
                        // A stop requested through Stop-UICanvasAsync usually returns here normally (the pipeline
                        // state says Stopped) rather than throwing; neither way is an error.
                        if (job.Stopping || ps.InvocationStateInfo.State == PSInvocationState.Stopped)
                            LoggingService.Info("Async job '" + name + "' stopped after " + (DateTime.UtcNow - job.Started).TotalSeconds.ToString("0.0") + " s", component: "CanvasBridge");
                        else if (firstError != null) Fail(job, firstError);
                        else LoggingService.Info("Async job '" + name + "' finished in " + (DateTime.UtcNow - job.Started).TotalSeconds.ToString("0.0") + " s", component: "CanvasBridge");
                    }
                }
                catch (PipelineStoppedException) { LoggingService.Info("Async job '" + name + "' stopped", component: "CanvasBridge"); }
                catch (Exception ex)
                {
                    // A terminating error (throw, a failed cmdlet with -ErrorAction Stop) surfaces here, not on the
                    // error stream: it is logged as the job's record and toasted like any other.
                    if (job.Stopping) LoggingService.Info("Async job '" + name + "' stopped", component: "CanvasBridge");
                    else { LoggingService.Warn("[async " + name + "] " + ex.Message, component: "CanvasBridge"); Fail(job, ex.Message); }
                }
                finally
                {
                    lock (_asyncJobs) { AsyncJob cur; if (_asyncJobs.TryGetValue(name, out cur) && ReferenceEquals(cur, job)) _asyncJobs.Remove(name); }
                    if (busy != null && busy.Element != null)
                        _ui.BeginInvoke((Action)(() => { busy.Element.IsEnabled = true; }));
                    try { if (rs != null) { rs.Close(); rs.Dispose(); } } catch { }
                }
            });
            return name;
        }

        /// <summary>A job's first error: logged with its name, and toasted so the operator learns of it.</summary>
        private void Fail(AsyncJob job, string message)
        {
            if (job.Stopping) return;
            LoggingService.Error("Async job '" + job.Name + "' failed: " + message, component: "CanvasBridge");
            try { Toast(job.Label + ": " + message, "error", 6000); } catch { }
        }

        /// <summary>Asks a job to stop (cooperative, returns at once). False when no such job runs.</summary>
        public bool StopAsync(string name)
        {
            AsyncJob job;
            lock (_asyncJobs) if (string.IsNullOrWhiteSpace(name) || !_asyncJobs.TryGetValue(name, out job)) return false;
            job.Stopping = true;
            var ps = job.Pipeline;
            try { if (ps != null) ps.BeginStop(null, null); } catch { }
            LoggingService.Info("Async job '" + job.Name + "' asked to stop", component: "CanvasBridge");
            return true;
        }

        /// <summary>The running jobs, oldest first: Name, Label, Started (UTC), Seconds, Stopping.</summary>
        public PSObject[] GetAsyncJobs()
        {
            AsyncJob[] jobs;
            lock (_asyncJobs) { jobs = new AsyncJob[_asyncJobs.Count]; _asyncJobs.Values.CopyTo(jobs, 0); }
            Array.Sort(jobs, (a, b) => a.Started.CompareTo(b.Started));
            var outp = new PSObject[jobs.Length];
            for (int i = 0; i < jobs.Length; i++)
            {
                var o = new PSObject();
                o.Properties.Add(new PSNoteProperty("Name", jobs[i].Name));
                o.Properties.Add(new PSNoteProperty("Label", jobs[i].Label));
                o.Properties.Add(new PSNoteProperty("Started", jobs[i].Started));
                o.Properties.Add(new PSNoteProperty("Seconds", Math.Round((DateTime.UtcNow - jobs[i].Started).TotalSeconds, 1)));
                o.Properties.Add(new PSNoteProperty("Stopping", jobs[i].Stopping));
                outp[i] = o;
            }
            return outp;
        }

        /// <summary>Shutdown: every job is asked to stop; none is waited for (a provisioning run can be hours long,
        /// and the window that could show its output is gone).</summary>
        private int StopAllAsync()
        {
            AsyncJob[] jobs;
            lock (_asyncJobs) { jobs = new AsyncJob[_asyncJobs.Count]; _asyncJobs.Values.CopyTo(jobs, 0); }
            foreach (var j in jobs) { j.Stopping = true; try { if (j.Pipeline != null) j.Pipeline.Stop(); } catch { } }
            return jobs.Length;
        }
    }
}
