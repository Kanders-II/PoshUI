// Copyright (c) 2025 Kanders-II. All rights reserved.
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
using System;
using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;

namespace Launcher.Services
{
    /// <summary>
    /// Files the engine writes for the script that started it - the result file, the test probe, a workflow's
    /// resume state - are created so that only the current user can read them (2.0): inheritance off, the
    /// current user as the only principal, the ACL applied at creation so no other reader ever gets a window.
    /// UTF-8 without a BOM. When the ACL cannot be built (an unusual account or file system) the file is written
    /// with the default permissions and the log says so once: the app's own result must not be lost over it.
    /// </summary>
    public static class SecureFile
    {
        private static bool _warned;

        public static void WriteUserOnly(string path, string text)
        {
            var bytes = new UTF8Encoding(false).GetBytes(text ?? "");
            FileSecurity sec = null;
            try
            {
                sec = new FileSecurity();
                sec.SetAccessRuleProtection(true, false);
                sec.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User, FileSystemRights.FullControl, AccessControlType.Allow));
            }
            catch (Exception ex)
            {
                sec = null;
                if (!_warned) { _warned = true; LoggingService.Warn("Could not restrict '" + path + "' to the current user: " + ex.Message + " (default permissions used)", component: "SecureFile"); }
            }
            // The ACL is applied when the file is created, so an existing file (a probe path reused by a harness)
            // is removed first rather than overwritten in place.
            try { if (File.Exists(path)) File.Delete(path); } catch { }
            using (var fs = sec != null
                ? new FileStream(path, FileMode.CreateNew, FileSystemRights.Write, FileShare.None, 4096, FileOptions.None, sec)
                : new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                fs.Write(bytes, 0, bytes.Length);
            }
        }
    }
}
