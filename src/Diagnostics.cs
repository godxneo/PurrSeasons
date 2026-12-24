using System;
using System.IO;
using System.Reflection;
using System.Text;
using Forms = System.Windows.Forms;

namespace Lakeside
{
    // Local-only diagnostics: a small log file the user can copy into a bug report.
    // Nothing is sent anywhere; the app stays fully offline.
    internal static class Diagnostics
    {
        internal static bool Enabled;
        const long MaxBytes = 512 * 1024;

        internal static string Folder
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData), "FourSeasonsLake");
            }
        }
        internal static string LogPath { get { return Path.Combine(Folder, "diagnostics.log"); } }
        internal static string Version
        {
            get
            {
                var v = Assembly.GetExecutingAssembly().GetName().Version;
                return v == null ? "?" : v.ToString();
            }
        }

        internal static void Log(string message)
        {
            if (!Enabled) return;
            try
            {
                Directory.CreateDirectory(Folder);
                if (File.Exists(LogPath) && new FileInfo(LogPath).Length > MaxBytes)
                {
                    var lines = File.ReadAllLines(LogPath);
                    int keep = Math.Min(lines.Length, 200);
                    var tail = new string[keep];
                    Array.Copy(lines, lines.Length - keep, tail, 0, keep);
                    File.WriteAllLines(LogPath, tail);
                }
                File.AppendAllText(LogPath,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + message + Environment.NewLine);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        internal static string Summary()
        {
            var sb = new StringBuilder();
            sb.AppendLine("PurrSeasons diagnostics");
            sb.AppendLine("Version: " + Version);
            sb.AppendLine("OS: " + Environment.OSVersion.VersionString);
            sb.AppendLine("CLR: " + Environment.Version);
            sb.AppendLine("64-bit process: " + Environment.Is64BitProcess);
            try
            {
                foreach (var s in Forms.Screen.AllScreens)
                    sb.AppendLine("Display: " + s.Bounds.Width + "x" + s.Bounds.Height +
                        " at " + s.Bounds.X + "," + s.Bounds.Y + (s.Primary ? " (primary)" : ""));
            }
            catch (Exception ex) { sb.AppendLine("Display: unavailable (" + ex.GetType().Name + ")"); }
            sb.AppendLine("Settings: " + Path.Combine(Folder, "view.ini"));
            sb.AppendLine("Log: " + LogPath);
            try
            {
                if (File.Exists(LogPath))
                {
                    var lines = File.ReadAllLines(LogPath);
                    sb.AppendLine("--- last log lines ---");
                    for (int i = Math.Max(0, lines.Length - 30); i < lines.Length; i++)
                        sb.AppendLine(lines[i]);
                }
            }
            catch (IOException) { }
            return sb.ToString();
        }
    }
}
