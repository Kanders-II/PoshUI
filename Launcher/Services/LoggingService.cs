// Copyright (c) 2025 Kanders-II. All rights reserved.
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Collections.Generic;

namespace Launcher.Services
{
    public class LoggingService
    {
        private static string LogDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");

        /// <summary>Where the logs are written. Defaults to <c>logs</c> beside the exe.</summary>
        public static string LogFolder { get { return LogDirectory; } }

        /// <summary>Redirects logging (an app's <c>LogDirectory</c> setting). Only effective before
        /// <see cref="Initialize"/>; a later call is ignored rather than splitting one run across two folders.</summary>
        public static void SetLogDirectory(string directory)
        {
            if (_initialized || string.IsNullOrWhiteSpace(directory)) return;
            LogDirectory = directory;
        }
        private static readonly Dictionary<string, LogFile> _logWriters = new Dictionary<string, LogFile>();
        private static bool _debugEnabled = false;
        private static bool _initialized = false;
        private const long MaxLogSize = 10 * 1024 * 1024; // 10MB
        private const int MaxBackups = 5;

        /// <summary>Opens the log files. Never throws for the log's sake: a folder that cannot be created or a
        /// file that cannot be opened costs the log lines, not the start of the application.</summary>
        public static void Initialize(bool debugEnabled = false)
        {
            if (_initialized) return;

            _debugEnabled = debugEnabled;

            // Ensure log directory exists
            try
            {
                if (!Directory.Exists(LogDirectory))
                {
                    Directory.CreateDirectory(LogDirectory);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Log directory could not be created ({LogDirectory}): {ex.Message}");
            }

            // Initialize main log file
            InitializeLogFile("main", "PoshUI.log");

            // Command log is always enabled
            InitializeLogFile("commands", "CommandLog.txt");

            // Initialize debug-specific log files if debug mode is enabled
            if (_debugEnabled)
            {
                InitializeLogFile("debug", "Debug.log");
                InitializeLogFile("validation", "Validation.log");
                InitializeLogFile("ui", "UI.log");
            }

            _initialized = true;
        }

        private static void InitializeLogFile(string category, string fileName)
        {
            var filePath = Path.Combine(LogDirectory, fileName);

            RotateIfLarge(filePath);

            Exception reason;
            var log = LogFile.TryOpen(filePath, out reason);
            if (log == null)
            {
                // The file is held without sharing (an editor, a backup agent, an engine from before
                // 1.5.2). Starting must never fail over the log, so this process writes beside it under
                // its own name - PoshUI.<pid>.log - and says why on the first line.
                var fallbackPath = Path.Combine(LogDirectory,
                    Path.GetFileNameWithoutExtension(fileName) + "." + Process.GetCurrentProcess().Id + Path.GetExtension(fileName));
                Exception fallbackReason;
                log = LogFile.TryOpen(fallbackPath, out fallbackReason);
                if (log == null)
                {
                    System.Diagnostics.Debug.WriteLine($"Log file could not be opened ({filePath}: {reason?.Message}; {fallbackPath}: {fallbackReason?.Message})");
                    return;
                }
                log.WriteLine(FormatLine(TraceEventType.Warning,
                    $"Log file {filePath} could not be opened ({reason?.Message}). Logging to {fallbackPath} for this run instead.",
                    "PoshUI", null));
            }
            _logWriters[category] = log;
        }

        /// <summary>Rotates a log that has outgrown <see cref="MaxLogSize"/>, but only when no other process
        /// has it open: a copy that is still running appends to the file and cannot have it moved from under
        /// it. Rotation then waits for the next start that finds the file free.</summary>
        private static void RotateIfLarge(string filePath)
        {
            try
            {
                if (!File.Exists(filePath)) return;
                if (new FileInfo(filePath).Length <= MaxLogSize) return;
                using (new FileStream(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
                RotateLogs(filePath);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Log rotation skipped for {Path.GetFileName(filePath)}: {ex.Message}");
            }
        }

        private static void RotateLogs(string filePath)
        {
            string directory = Path.GetDirectoryName(filePath);
            string fileName = Path.GetFileNameWithoutExtension(filePath);
            string extension = Path.GetExtension(filePath);

            // 1. Delete the oldest backup if it exists
            string oldestBackup = Path.Combine(directory, $"{fileName}.{MaxBackups}{extension}");
            if (File.Exists(oldestBackup))
            {
                File.Delete(oldestBackup);
            }

            // 2. Shift existing backups (e.g., log.1 -> log.2)
            for (int i = MaxBackups - 1; i >= 1; i--)
            {
                string source = Path.Combine(directory, $"{fileName}.{i}{extension}");
                string target = Path.Combine(directory, $"{fileName}.{i + 1}{extension}");
                if (File.Exists(source))
                {
                    File.Move(source, target);
                }
            }

            // 3. Move current log to .1
            string firstBackup = Path.Combine(directory, $"{fileName}.1{extension}");
            File.Move(filePath, firstBackup);
        }

        /// <summary>Appends text to a file other processes may be appending to as well (an app's own output
        /// log, the crash log). Opens the file shared for the one write, so a second copy of the app writing
        /// the same file is not an error. UTF-8 without BOM.</summary>
        public static void AppendShared(string filePath, string text)
        {
            using (var stream = new FileStream(filePath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite))
            using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
            {
                writer.Write(text);
            }
        }

        public static void Trace(string message, string component = null, string file = null)
        {
            LogMessage(TraceEventType.Verbose, message, component, file);
        }

        public static void Debug(string message, string component = null, string file = null)
        {
            LogMessage(TraceEventType.Information, message, component, file);
        }

        public static void Info(string message, string component = null, string file = null)
        {
            LogMessage(TraceEventType.Information, message, component, file);
        }

        public static void Warn(string message, string component = null, string file = null)
        {
            LogMessage(TraceEventType.Warning, message, component, file);
        }

        public static void Error(string message, Exception ex = null, string component = null, string file = null)
        {
            if (ex != null)
            {
                message = $"{message} Exception: {ex}";
            }
            LogMessage(TraceEventType.Error, message, component, file);
        }

        public static void Fatal(string message, Exception ex = null, string component = null, string file = null)
        {
            if (ex != null)
            {
                message = $"{message} Exception: {ex}";
            }
            LogMessage(TraceEventType.Critical, message, component, file);
        }

        private static void LogMessage(TraceEventType eventType, string message, string component = null, string file = null, string category = "main")
        {
            try
            {
                // Skip debug/trace messages in production mode
                if (!_debugEnabled && (eventType == TraceEventType.Verbose || eventType == TraceEventType.Information))
                {
                    // Only log Info+ in production mode
                    if (eventType == TraceEventType.Information && category == "main")
                    {
                        // Allow Info messages in main log
                    }
                    else if (eventType == TraceEventType.Verbose)
                    {
                        return; // Skip trace messages in production
                    }
                }

                string logLine = FormatLine(eventType, message, component, file);

                // Write to appropriate log file
                LogFile target;
                if (!_logWriters.TryGetValue(category, out target))
                {
                    _logWriters.TryGetValue("main", out target);
                }
                if (target != null)
                {
                    target.WriteLine(logLine);
                }
            }
            catch (Exception ex)
            {
                // If logging fails, write to debug output as last resort
                System.Diagnostics.Debug.WriteLine($"Logging failed: {ex.Message}");
            }
        }

        /// <summary>One CMTrace-format line, exactly as every PoshUI release has written it.</summary>
        private static string FormatLine(TraceEventType eventType, string message, string component, string file)
        {
            // Sanitize message for CMTrace (no line breaks)
            message = message?.Replace("\r", " ").Replace("\n", " ");

            // CMTrace type: 1=Info, 2=Warning, 3=Error
            int cmType = 1;
            switch (eventType)
            {
                case TraceEventType.Warning:
                    cmType = 2;
                    break;
                case TraceEventType.Error:
                case TraceEventType.Critical:
                    cmType = 3;
                    break;
                default:
                    cmType = 1;
                    break;
            }

            string logComponent = component ?? "PoshUI";
            string context = System.Security.Principal.WindowsIdentity.GetCurrent().Name;
            int threadId = System.Threading.Thread.CurrentThread.ManagedThreadId;
            string logFile = file ?? string.Empty;
            return $"<![LOG[{message}]LOG]!>" +
                $"<time=\"{DateTime.Now:HH:mm:ss.ffffff}\" " +
                $"date=\"{DateTime.Now:M-d-yyyy}\" " +
                $"component=\"{logComponent}\" " +
                $"context=\"{context}\" " +
                $"type=\"{cmType}\" " +
                $"thread=\"{threadId}\" " +
                $"file=\"{logFile}\">";
        }

        // Specialized logging methods for different categories
        public static void LogCommand(string message, string component = null)
        {
            LogMessage(TraceEventType.Information, $"[CMD] {message}", component, null, "commands");
        }

        public static void LogValidation(string message, string component = null)
        {
            if (_debugEnabled)
            {
                LogMessage(TraceEventType.Information, $"[VAL] {message}", component, null, "validation");
            }
        }

        public static void LogUI(string message, string component = null)
        {
            if (_debugEnabled)
            {
                LogMessage(TraceEventType.Information, $"[UI] {message}", component, null, "ui");
            }
        }

        public static void LogDebug(string message, string component = null)
        {
            if (_debugEnabled)
            {
                LogMessage(TraceEventType.Verbose, $"[DEBUG] {message}", component, null, "debug");
            }
        }

        public static void Shutdown()
        {
            try
            {
                foreach (var writer in _logWriters.Values)
                {
                    writer?.Dispose();
                }
                _logWriters.Clear();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error shutting down logging: {ex.Message}");
            }
        }

        /// <summary>
        /// One open log file that other PoshUI processes may be writing too: a second copy of an app, a
        /// restart whose new window comes up before the old one closes, two apps sharing a log folder.
        /// The stream is opened with <see cref="FileShare.ReadWrite"/>, so a second open is not an error,
        /// and every line is written at the file's current end under a named mutex. Both matter: a stream
        /// that only shared the file would still keep its own position and write over the lines the other
        /// process had appended since. Flushes after every line, as before.
        /// </summary>
        private sealed class LogFile : IDisposable
        {
            private readonly FileStream _stream;
            private readonly StreamWriter _writer;
            private readonly System.Threading.Mutex _mutex;   // null when none could be created; _sync still serialises this process's threads
            private readonly object _sync = new object();
            private const int MutexWaitMs = 2000;             // a stuck holder costs one unlocked write, never a hang

            private LogFile(FileStream stream, StreamWriter writer, System.Threading.Mutex mutex)
            {
                _stream = stream;
                _writer = writer;
                _mutex = mutex;
            }

            /// <summary>Opens (or creates) the file for shared appending. Returns null, with the reason, when the
            /// file cannot be opened - typically because another process holds it without sharing.</summary>
            public static LogFile TryOpen(string path, out Exception reason)
            {
                reason = null;
                FileStream stream = null;
                try
                {
                    stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
                    var writer = new StreamWriter(stream, new UTF8Encoding(false));
                    System.Threading.Mutex mutex = null;
                    try { mutex = new System.Threading.Mutex(false, MutexNameFor(path)); } catch { /* write without cross-process locking */ }
                    return new LogFile(stream, writer, mutex);
                }
                catch (Exception ex)
                {
                    reason = ex;
                    if (stream != null) { try { stream.Dispose(); } catch { } }
                    return null;
                }
            }

            /// <summary>A session-local mutex name for a path. Names may not contain backslashes and are limited
            /// in length, so the full, case-folded path is hashed.</summary>
            private static string MutexNameFor(string path)
            {
                string full = System.IO.Path.GetFullPath(path).ToUpperInvariant();
                using (var sha = System.Security.Cryptography.SHA256.Create())
                {
                    var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(full));
                    return "PoshUI.Log." + BitConverter.ToString(hash, 0, 16).Replace("-", "");
                }
            }

            public void WriteLine(string line)
            {
                lock (_sync)
                {
                    bool held = Acquire();
                    try
                    {
                        _stream.Seek(0, SeekOrigin.End);
                        _writer.WriteLine(line);
                        _writer.Flush();
                    }
                    finally
                    {
                        if (held) { try { _mutex.ReleaseMutex(); } catch { } }
                    }
                }
            }

            private bool Acquire()
            {
                if (_mutex == null) return false;
                try { return _mutex.WaitOne(MutexWaitMs); }
                catch (System.Threading.AbandonedMutexException) { return true; }   // the holder died mid-write; the mutex is ours now
                catch { return false; }
            }

            public void Dispose()
            {
                try { _writer.Flush(); _writer.Close(); } catch { }
                try { if (_mutex != null) _mutex.Dispose(); } catch { }
            }
        }
    }
}
