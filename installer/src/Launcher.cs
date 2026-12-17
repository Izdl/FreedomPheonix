using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows.Forms;

[assembly: AssemblyTitle("Discord")]
[assembly: AssemblyDescription("Discord launcher by izdl")]
[assembly: AssemblyProduct("Discord")]
[assembly: AssemblyCompany("izdl")]
[assembly: AssemblyCopyright("Made by izdl - https://github.com/Izdl")]
[assembly: AssemblyVersion("2.0.101.321")]
[assembly: AssemblyFileVersion("2.0.101.321")]

namespace DiscordApp
{
    static class Launcher
    {
        const string BundledPhoenix = "2.0.101321";

        [STAThread]
        static int Main(string[] args)
        {
            string dir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            RunAutoPatch(dir);
            string engine = Path.Combine(Path.Combine(dir, "engine"), "engine.exe");
            if (!File.Exists(engine))
            {
                MessageBox.Show("Discord is not installed correctly.\n\nRun the Discord installer again.",
                    "Discord", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }

            try
            {
                string build = PickPhoenixBuild(dir, engine);
                StartPhoenixUpdate(dir, engine);
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = engine;
                psi.Arguments = "launch --channel phoenix";
                if (build != null) psi.Arguments += " --build " + build;
                psi.WorkingDirectory = dir;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                psi.EnvironmentVariables["NO_COLOR"] = "1";
                Process.Start(psi);
                return 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Discord could not start.\n\n" + ex.Message,
                    "Discord", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }

        // Starts the newest Stable Phoenix build on this PC that the engine's check accepts. If a
        // newer build does not pass, an older passing build is used (ultimately the bundled one).
        // PhoeCord 1.3.5's own follow check rejects 2.0.x builds that have no signature table, so
        // the launcher selects the build and uses the config pin only as a fallback.
        static string PickPhoenixBuild(string dir, string engine)
        {
            try
            {
                string root = Path.Combine(dir, @"phoenix\DiscordPhoenix");
                List<KeyValuePair<Version, string>> builds = new List<KeyValuePair<Version, string>>();
                string app = Path.Combine(root, @"app\Discord.exe");
                if (File.Exists(app)) AddBuild(builds, BundledPhoenix, app);
                string buildsDir = Path.Combine(root, "phoecord-builds");
                if (Directory.Exists(buildsDir))
                {
                    foreach (string sub in Directory.GetDirectories(buildsDir))
                    {
                        string exe = Path.Combine(sub, "Discord.exe");
                        if (File.Exists(exe)) AddBuild(builds, Path.GetFileName(sub), exe);
                    }
                }
                builds.Sort(delegate (KeyValuePair<Version, string> a, KeyValuePair<Version, string> b)
                {
                    return b.Key.CompareTo(a.Key);
                });
                foreach (KeyValuePair<Version, string> b in builds)
                {
                    if (CheckBuild(engine, dir, b.Value)) return VersionText(b.Key);
                }
            }
            catch { }
            return BundledPhoenix;
        }

        static void AddBuild(List<KeyValuePair<Version, string>> list, string name, string exe)
        {
            if (!Regex.IsMatch(name, @"^\d+(\.\d+){2,3}$")) return;
            Version v;
            if (!Version.TryParse(name, out v)) return;
            list.Add(new KeyValuePair<Version, string>(v, exe));
        }

        static string VersionText(Version v)
        {
            return v.Major + "." + v.Minor + "." + v.Build;
        }

        static bool CheckBuild(string engine, string dir, string exe)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = engine;
                psi.Arguments = "check --no-addresses \"" + exe + "\"";
                psi.WorkingDirectory = dir;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.EnvironmentVariables["NO_COLOR"] = "1";
                using (Process p = Process.Start(psi))
                {
                    if (p == null) return false;
                    p.OutputDataReceived += delegate { };
                    p.ErrorDataReceived += delegate { };
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();
                    if (!p.WaitForExit(120000))
                    {
                        try { p.Kill(); } catch { }
                        return false;
                    }
                    p.WaitForExit();
                    return p.ExitCode == 0;
                }
            }
            catch { return false; }
        }

        // Downloads the newest Stable Phoenix build beside the installed one in the background.
        static void StartPhoenixUpdate(string dir, string engine)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = engine;
                psi.Arguments = "phoenix-update --release stable";
                psi.WorkingDirectory = dir;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                psi.EnvironmentVariables["NO_COLOR"] = "1";
                Process.Start(psi);
            }
            catch { }
        }

        // Installs a verified update that was downloaded earlier, then starts a background check.
        static void RunAutoPatch(string dir)
        {
            try
            {
                string ap = Path.Combine(dir, "AutoPatch.exe");
                if (!File.Exists(ap)) return;
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = ap;
                psi.WorkingDirectory = dir;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                Process p = Process.Start(psi);
                if (p != null) p.WaitForExit(20000);
            }
            catch { }
        }
    }
}
