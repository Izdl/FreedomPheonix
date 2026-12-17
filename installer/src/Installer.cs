using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32;

[assembly: AssemblyTitle("FreedomPheonix Installer")]
[assembly: AssemblyDescription("FreedomPheonix Installer by izdl")]
[assembly: AssemblyProduct("FreedomPheonix Installer by izdl")]
[assembly: AssemblyCompany("izdl")]
[assembly: AssemblyCopyright("Made by izdl - https://github.com/Izdl")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace DiscordSetup
{
    public class Options
    {
        public bool Silent;
        public string Dir;
        public bool NoShortcuts;
        public string Preview;
        public string Style; // "freedom" or "discord"

        public const string AppVersion = "2.0.101321";

        public static Options Parse(string[] args)
        {
            Options o = new Options();
            o.Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Discord");
            bool styleGiven = false;
            foreach (string a in args)
            {
                if (a.Equals("/S", StringComparison.OrdinalIgnoreCase) || a.Equals("/silent", StringComparison.OrdinalIgnoreCase))
                    o.Silent = true;
                else if (a.StartsWith("/dir=", StringComparison.OrdinalIgnoreCase))
                    o.Dir = a.Substring(5).Trim('"');
                else if (a.Equals("/noshortcuts", StringComparison.OrdinalIgnoreCase))
                    o.NoShortcuts = true;
                else if (a.StartsWith("/preview=", StringComparison.OrdinalIgnoreCase))
                    o.Preview = a.Substring(9).ToLowerInvariant();
                else if (a.StartsWith("/style=", StringComparison.OrdinalIgnoreCase))
                {
                    string st = a.Substring(7).Trim('"').ToLowerInvariant();
                    o.Style = st == "discord" ? "discord" : "freedom";
                    styleGiven = true;
                }
            }
            if (!styleGiven)
            {
                // A reinstall keeps the style chosen before; a fresh install defaults to FreedomPheonix.
                o.Style = InstallerCore.ReadStyle(o.Dir) ?? "freedom";
            }
            return o;
        }
    }

    public class InstallProgress
    {
        public int Step;
        public double Percent;
        public string Detail;
    }

    public class InstallResult
    {
        public string Dir;
        public int PluginsEnabled;
        public int PluginsSelected;
        public int PluginsAvailable;
        public bool VencordFound;
        public string VencordName;
        public int VencordEnabled;
        public int VencordMatched;
        public bool ShortcutsCreated;
    }

    public class VencordInfo
    {
        public bool Found;
        public string Path;
        public string Name;
        public int EnabledCount;
        public int MatchedCount;
    }

    public class CatalogPlugin
    {
        public string Name;
        public string Description;
        public string Authors;
        public string Tags;
        public string EngineId;
        public string Kind;          // "vencord" (works on Phoenix), "unavailable", "extra" (Phoenix-only)
        public bool Enabled;

        public bool Available
        {
            get { return Kind != "unavailable"; }
        }
        public bool IsExtra
        {
            get { return Kind == "extra"; }
        }
    }

    public static class Catalog
    {
        static List<CatalogPlugin> _items;

        public static List<CatalogPlugin> Items
        {
            get
            {
                if (_items == null) _items = Load();
                return _items;
            }
        }

        static List<CatalogPlugin> Load()
        {
            List<CatalogPlugin> list = new List<CatalogPlugin>();
            string text = InstallerCore.ReadTextResource("catalog.tsv");
            string[] lines = text.Split(new char[] { '\n' });
            foreach (string raw in lines)
            {
                string line = raw.TrimEnd('\r');
                if (line.Length == 0 || line.StartsWith("#")) continue;
                string[] f = line.Split('\t');
                if (f.Length < 6) continue;
                CatalogPlugin p = new CatalogPlugin();
                p.Name = f[0];
                p.Description = f[1];
                p.Authors = f[2];
                p.Tags = f[3];
                p.EngineId = f[4];
                p.Kind = f[5];
                p.Enabled = false;
                list.Add(p);
            }
            return list;
        }

        // On a first install every plugin starts off. On a reinstall the selection comes
        // from the PhoeCord config that is already on the PC (ReadPreviousSelection).
        public static HashSet<string> DefaultSelection(string dir)
        {
            HashSet<string> prev = InstallerCore.ReadPreviousSelection(dir);
            if (prev != null) return prev;
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }
    }

    public static class InstallerCore
    {
        public const string Author = "izdl";
        public const string AuthorUrl = "https://github.com/Izdl";
        public const string PhoenixBuild = "2.0.101321";
        const string PayloadMagic = "DCSETUP1";

        public static VencordInfo DetectVencord(List<CatalogPlugin> catalog)
        {
            VencordInfo info = new VencordInfo();
            string appdata = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string[][] candidates = new string[][]
            {
                new string[] { "Vencord", "Vencord\\settings\\settings.json" },
                new string[] { "Equicord", "Equicord\\settings\\settings.json" },
                new string[] { "Vesktop", "vesktop\\settings\\settings.json" },
                new string[] { "Vesktop", "Vesktop\\settings\\settings.json" }
            };
            foreach (string[] c in candidates)
            {
                string p = Path.Combine(appdata, c[1]);
                if (File.Exists(p))
                {
                    info.Found = true;
                    info.Path = p;
                    info.Name = c[0];
                    break;
                }
            }
            if (!info.Found) return info;

            HashSet<string> supported = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (CatalogPlugin p in catalog)
            {
                if (p.Kind == "vencord") supported.Add(p.Name);
            }
            string text = "";
            bool parsed = false;
            try
            {
                text = File.ReadAllText(info.Path);
                JavaScriptSerializer js = new JavaScriptSerializer();
                js.MaxJsonLength = int.MaxValue;
                Dictionary<string, object> root = js.Deserialize<Dictionary<string, object>>(text);
                object pluginsObj;
                Dictionary<string, object> plugins = null;
                if (root != null && root.TryGetValue("plugins", out pluginsObj))
                    plugins = pluginsObj as Dictionary<string, object>;
                if (plugins != null)
                {
                    foreach (KeyValuePair<string, object> kv in plugins)
                    {
                        Dictionary<string, object> pv = kv.Value as Dictionary<string, object>;
                        if (pv == null) continue;
                        object en;
                        if (pv.TryGetValue("enabled", out en) && en is bool && (bool)en)
                        {
                            info.EnabledCount++;
                            if (supported.Contains(kv.Key)) info.MatchedCount++;
                        }
                    }
                    parsed = true;
                }
            }
            catch { }
            if (!parsed && text.Length > 0)
            {
                try
                {
                    MatchCollection ms = Regex.Matches(text, "\"([^\"]+)\"\\s*:\\s*\\{[^{}]*?\"enabled\"\\s*:\\s*true");
                    HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (Match m in ms)
                    {
                        string name = m.Groups[1].Value;
                        if (!seen.Add(name)) continue;
                        info.EnabledCount++;
                        if (supported.Contains(name)) info.MatchedCount++;
                    }
                }
                catch { }
            }
            return info;
        }

        // Returns "freedom" or "discord" from an earlier install (style.txt), or null when
        // there is no earlier install. Old installs without style.txt count as "discord".
        public static string ReadStyle(string dir)
        {
            try
            {
                string full = Path.GetFullPath(dir);
                string p = Path.Combine(full, "style.txt");
                if (File.Exists(p))
                {
                    string s = File.ReadAllText(p).Trim().ToLowerInvariant();
                    if (s == "freedom" || s == "discord") return s;
                }
                if (Directory.Exists(Path.Combine(full, @"data\phoecord"))) return "discord";
            }
            catch { }
            return null;
        }

        // Returns the plugin ids enabled in an existing PhoeCord config, or null when no
        // earlier config exists (first install). It checks the target install folder first
        // and then the old PhoeCord app data folder.
        public static HashSet<string> ReadPreviousSelection(string dir)
        {
            try
            {
                string full = Path.GetFullPath(dir);
                string path = Path.Combine(full, @"data\phoecord\config.toml");
                if (!File.Exists(path))
                {
                    string appdata = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                    path = Path.Combine(appdata, @"phoecord\config.toml");
                }
                if (!File.Exists(path)) return null;
                return ParseEnabledPlugins(path);
            }
            catch { return null; }
        }

        static HashSet<string> ParseEnabledPlugins(string path)
        {
            HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string section = null;
            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    string name = line.Substring(1, line.Length - 2).Trim();
                    if (name.StartsWith("plugins.", StringComparison.OrdinalIgnoreCase))
                        section = name.Substring(8).Trim().Trim('"');
                    else
                        section = null;
                    continue;
                }
                if (section == null || section.Length == 0) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line.Substring(0, eq).Trim();
                if (key != "enabled") continue;
                string val = line.Substring(eq + 1).Trim();
                if (val.Equals("true", StringComparison.OrdinalIgnoreCase) || val == "\"true\"")
                    set.Add(section);
                else
                    set.Remove(section);
            }
            return set;
        }

        public static InstallResult Run(Options o, HashSet<string> selectedIds, Action<InstallProgress> report)
        {
            string dir = Path.GetFullPath(o.Dir).TrimEnd('\\');
            bool freedom = o.Style != "discord";
            if (selectedIds == null) selectedIds = Catalog.DefaultSelection(dir);
            InstallResult res = new InstallResult();
            res.Dir = dir;
            res.PluginsAvailable = 0;
            foreach (CatalogPlugin p in Catalog.Items)
            {
                if (!string.IsNullOrEmpty(p.EngineId)) res.PluginsAvailable++;
            }

            Directory.CreateDirectory(dir);
            KillInside(dir);

            // Step 0: extract the bundled Phoenix client and engine.
            Report(report, 0, 2, "Preparing files...");
            ExtractPayload(dir);
            Report(report, 0, 54, "Discord files extracted");

            File.WriteAllBytes(Path.Combine(dir, "Discord.exe"), ReadBytesResource("launcher.bin"));
            File.WriteAllBytes(Path.Combine(dir, "Uninstall.exe"), ReadBytesResource("uninstaller.bin"));
            File.WriteAllBytes(Path.Combine(dir, "AutoPatch.exe"), ReadBytesResource("autopatcher.bin"));
            File.WriteAllText(Path.Combine(dir, "portable.txt"), "");
            File.WriteAllText(Path.Combine(dir, "style.txt"), freedom ? "freedom" : "discord");
            try { File.WriteAllBytes(Path.Combine(dir, "freedom.ico"), ReadBytesResource("freedom.ico")); } catch (Exception ex) { Log("icon warning: " + ex.Message); }

            // Step 1: configuration, latest Phoenix, Vencord import.
            Report(report, 1, 57, "Writing the plugin configuration...");
            CliResult r = Engine(dir, "enable no_track", 20000);
            if (r.Exit != 0) throw new Exception("Could not create the plugin configuration: " + r.ShortError());
            PatchConfig(dir, null);

            Report(report, 1, 57, "Checking for the latest Discord Phoenix...");
            Report(report, 1, 58, UpdatePhoenix(dir, report));
            string fallbackPin = FindFallbackPin(dir);
            if (fallbackPin != null)
            {
                PatchConfig(dir, fallbackPin);
                Log("phoenix fallback pin: " + fallbackPin);
            }

            VencordInfo vi = DetectVencord(Catalog.Items);
            res.VencordFound = vi.Found;
            res.VencordName = vi.Name;
            res.VencordEnabled = vi.EnabledCount;
            res.VencordMatched = vi.MatchedCount;
            if (vi.Found)
            {
                Report(report, 1, 60, "Importing settings from " + vi.Name + "...");
                CliResult imp = Engine(dir, "import-vencord --path \"" + vi.Path + "\"", 30000);
                if (imp.Exit != 0)
                {
                    Log("import-vencord warning: " + imp.Output + " " + imp.Error);
                }
            }
            Report(report, 1, 63, "Configuration ready");

            // Step 2: enable/disable plugins to match the selection.
            // no_track is not in the picker list, so switch it here: keep it only if it
            // was on before or the caller selected it.
            if (!selectedIds.Contains("no_track"))
            {
                CliResult nt = Engine(dir, "disable no_track", 15000);
                if (nt.Exit != 0) Log("plugin switch failed (no_track): " + nt.Output + " " + nt.Error);
            }
            List<CatalogPlugin> available = new List<CatalogPlugin>();
            foreach (CatalogPlugin p in Catalog.Items)
            {
                if (!string.IsNullOrEmpty(p.EngineId)) available.Add(p);
            }
            int total = available.Count;
            int done = 0;
            int selectedCount = 0;
            foreach (CatalogPlugin p in available)
            {
                bool on = selectedIds.Contains(p.EngineId);
                if (on) selectedCount++;
                CliResult s = Engine(dir, (on ? "enable " : "disable ") + p.EngineId, 15000);
                if (s.Exit != 0)
                {
                    Log("plugin switch failed (" + p.EngineId + "): " + s.Output + " " + s.Error);
                }
                done++;
                double pct = 64 + 26.0 * done / Math.Max(1, total);
                Report(report, 2, pct, "Applying plugins: " + done + " / " + total);
            }
            res.PluginsSelected = selectedCount;
            CliResult list = Engine(dir, "plugins", 20000);
            int onCount = 0;
            if (list.Exit == 0)
            {
                foreach (string line in list.Output.Split('\n'))
                {
                    if (line.TrimStart().StartsWith("on ")) onCount++;
                }
            }
            res.PluginsEnabled = onCount;
            Report(report, 2, 90, onCount + " plugins enabled");

            // Step 3: local certificate.
            Report(report, 3, 91, "Setting up the local certificate...");
            CliResult trust = Engine(dir, "trust", 90000);
            if (trust.Exit != 0)
            {
                throw new Exception("Could not trust the local certificate: " + trust.ShortError());
            }
            Report(report, 3, 95, "Secure connections ready");

            // Step 4: bring over any earlier Discord data.
            Report(report, 4, 95, "Checking for earlier Discord data...");
            string mig = MigrateData(dir);
            Report(report, 4, 97, mig);

            // Step 5: clean older files, shortcuts, uninstall entry.
            Report(report, 5, 97, "Finishing up...");
            CleanupOld();
            bool shortcuts = false;
            if (!o.NoShortcuts)
            {
                try
                {
                    CreateShortcuts(dir, freedom);
                    shortcuts = true;
                }
                catch (Exception ex)
                {
                    Log("shortcut warning: " + ex.Message);
                }
            }
            WriteRegistry(dir, freedom);
            res.ShortcutsCreated = shortcuts;
            Report(report, 5, 100, "Done");
            return res;
        }

        static void Report(Action<InstallProgress> cb, int step, double pct, string detail)
        {
            if (cb == null) return;
            InstallProgress p = new InstallProgress();
            p.Step = step;
            p.Percent = pct;
            p.Detail = detail;
            cb(p);
        }

        static void ExtractPayload(string dir)
        {
            string exe = Assembly.GetExecutingAssembly().Location;
            string tempDir = Path.Combine(Path.GetTempPath(), "DiscordSetup_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            string archive = Path.Combine(tempDir, "payload.7z");
            string sevenzr = Path.Combine(tempDir, "7zr.exe");
            try
            {
                long size;
                long totalLen = new FileInfo(exe).Length;
                using (FileStream fs = new FileStream(exe, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (totalLen < 32) throw new Exception("Installer payload is missing. Download the installer again.");
                    fs.Seek(-16, SeekOrigin.End);
                    byte[] tail = new byte[16];
                    ReadExact(fs, tail, 16);
                    string magic = Encoding.ASCII.GetString(tail, 0, 8);
                    if (magic != PayloadMagic) throw new Exception("Installer payload is missing. Download the installer again.");
                    size = BitConverter.ToInt64(tail, 8);
                    if (size <= 0 || size > totalLen - 16) throw new Exception("Installer payload is damaged. Download the installer again.");
                    long offset = totalLen - 16 - size;
                    fs.Seek(offset, SeekOrigin.Begin);
                    using (FileStream outFs = new FileStream(archive, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        byte[] buf = new byte[1024 * 1024];
                        long left = size;
                        while (left > 0)
                        {
                            int n = fs.Read(buf, 0, (int)Math.Min(buf.Length, left));
                            if (n <= 0) break;
                            outFs.Write(buf, 0, n);
                            left -= n;
                        }
                        if (left != 0) throw new Exception("Installer payload could not be read.");
                    }
                }

                File.WriteAllBytes(sevenzr, ReadBytesResource("7zr.exe"));
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = sevenzr;
                psi.Arguments = "x -o\"" + dir + "\" -y \"" + archive + "\"";
                psi.WorkingDirectory = tempDir;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                StringBuilder outText = new StringBuilder();
                StringBuilder errText = new StringBuilder();
                using (Process p = new Process())
                {
                    p.StartInfo = psi;
                    p.OutputDataReceived += delegate (object s, DataReceivedEventArgs e) { if (e.Data != null) outText.AppendLine(e.Data); };
                    p.ErrorDataReceived += delegate (object s, DataReceivedEventArgs e) { if (e.Data != null) errText.AppendLine(e.Data); };
                    p.Start();
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();
                    if (!p.WaitForExit(600000))
                    {
                        try { p.Kill(); } catch { }
                        throw new Exception("Extracting Discord files timed out.");
                    }
                    p.WaitForExit();
                    if (p.ExitCode != 0)
                        throw new Exception("Extracting Discord files failed: " + errText.ToString().Trim());
                }
            }
            finally
            {
                try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }
            }
        }

        static void ReadExact(Stream s, byte[] buf, int count)
        {
            int got = 0;
            while (got < count)
            {
                int n = s.Read(buf, got, count - got);
                if (n <= 0) throw new Exception("Unexpected end of installer file.");
                got += n;
            }
        }

        // Writes [phoenix] release = "stable". `pin` adds build = "<version>" only as a
        // fallback when the newest Stable Phoenix build does not pass the engine's check.
        static void PatchConfig(string dir, string pin)
        {
            string path = Path.Combine(dir, @"data\phoecord\config.toml");
            if (!File.Exists(path)) throw new Exception("The plugin configuration was not created.");
            string text = File.ReadAllText(path, Encoding.UTF8);
            string[] lines = Regex.Split(text, "\r?\n");
            List<string> kept = new List<string>();
            bool inPhoenix = false;
            bool hasPhoenix = false;
            foreach (string line in lines)
            {
                string trimmed = line.Trim();
                if (trimmed.StartsWith("[") && trimmed.EndsWith("]"))
                {
                    inPhoenix = trimmed == "[phoenix]";
                    if (inPhoenix) hasPhoenix = true;
                }
                else if (inPhoenix)
                {
                    if (Regex.IsMatch(line, @"^\s*(build|release)\s*=")) continue;
                }
                kept.Add(line);
            }
            text = string.Join("\r\n", kept.ToArray());
            string section = "[phoenix]\r\n";
            if (!string.IsNullOrEmpty(pin)) section += "build = \"" + pin + "\"\r\n";
            section += "release = \"stable\"";
            if (hasPhoenix) text = text.Replace("[phoenix]", section);
            else text += "\r\n" + section + "\r\n";
            File.WriteAllText(path, text, new UTF8Encoding(false));
        }

        // Asks the bundled engine to download and verify the newest Discord Phoenix stable
        // build from Discord's manifest (SHA-256 checked by the engine). The engine keeps
        // that build beside the bundled client. If the network or Discord is unavailable,
        // the bundled client stays in use.
        static string UpdatePhoenix(string dir, Action<InstallProgress> report)
        {
            StringBuilder outText = new StringBuilder();
            try
            {
                string exe = Path.Combine(dir, @"engine\engine.exe");
                if (!File.Exists(exe)) return "Discord files extracted";
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = exe;
                psi.Arguments = "phoenix-update --release stable";
                psi.WorkingDirectory = dir;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.EnvironmentVariables["NO_COLOR"] = "1";
                using (Process p = new Process())
                {
                    p.StartInfo = psi;
                    p.OutputDataReceived += delegate (object s, DataReceivedEventArgs e)
                    {
                        if (e.Data == null) return;
                        outText.AppendLine(e.Data);
                        Match m = Regex.Match(e.Data, @"\((\d+)%\)");
                        if (m.Success)
                        {
                            int pct;
                            if (int.TryParse(m.Groups[1].Value, out pct))
                                Report(report, 1, 57 + 3.0 * Math.Min(100, pct) / 100.0, "Downloading Discord Phoenix... " + pct + "%");
                        }
                    };
                    p.ErrorDataReceived += delegate (object s, DataReceivedEventArgs e) { if (e.Data != null) outText.AppendLine(e.Data); };
                    p.Start();
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();
                    if (!p.WaitForExit(600000))
                    {
                        try { p.Kill(); } catch { }
                        Log("phoenix-update timed out");
                        return "Discord Phoenix update timed out; using bundled files";
                    }
                    p.WaitForExit();
                }
                string text = outText.ToString();
                Log("phoenix-update: " + text.Trim());
                if (text.IndexOf("downloaded and checked", StringComparison.OrdinalIgnoreCase) >= 0)
                    return "Latest Discord Phoenix downloaded";
                if (text.IndexOf("already at its newest", StringComparison.OrdinalIgnoreCase) >= 0)
                    return "Discord Phoenix is up to date";
                if (text.IndexOf("could not be downloaded", StringComparison.OrdinalIgnoreCase) >= 0)
                    return "Discord Phoenix update failed; using bundled files";
                return "Using bundled Discord Phoenix";
            }
            catch (Exception ex)
            {
                Log("phoenix-update warning: " + ex.Message);
                return "Using bundled Discord Phoenix";
            }
        }

        // Returns null when the newest Stable build passes the engine's check (no pin needed).
        // When it fails, returns the newest older build that passes, else the bundled build.
        static string FindFallbackPin(string dir)
        {
            try
            {
                string root = Path.Combine(dir, @"phoenix\DiscordPhoenix");
                List<KeyValuePair<Version, string>> builds = new List<KeyValuePair<Version, string>>();
                string app = Path.Combine(root, @"app\Discord.exe");
                if (File.Exists(app)) AddBuildVersion(builds, PhoenixBuild, app);
                string buildsDir = Path.Combine(root, "phoecord-builds");
                if (Directory.Exists(buildsDir))
                {
                    foreach (string sub in Directory.GetDirectories(buildsDir))
                    {
                        string exe = Path.Combine(sub, "Discord.exe");
                        if (File.Exists(exe)) AddBuildVersion(builds, Path.GetFileName(sub), exe);
                    }
                }
                builds.Sort(delegate (KeyValuePair<Version, string> a, KeyValuePair<Version, string> b)
                {
                    return b.Key.CompareTo(a.Key);
                });
                bool first = true;
                foreach (KeyValuePair<Version, string> b in builds)
                {
                    bool ok = false;
                    try
                    {
                        CliResult chk = Engine(dir, "check --no-addresses \"" + b.Value + "\"", 120000);
                        ok = chk.Exit == 0;
                    }
                    catch { ok = false; }
                    Log("phoenix check " + b.Key + ": " + (ok ? "passed" : "failed"));
                    if (first)
                    {
                        if (ok) return null;
                        first = false;
                    }
                    else if (ok)
                    {
                        return b.Key.Major + "." + b.Key.Minor + "." + b.Key.Build;
                    }
                }
            }
            catch { }
            return PhoenixBuild;
        }

        static void AddBuildVersion(List<KeyValuePair<Version, string>> list, string name, string exe)
        {
            if (!Regex.IsMatch(name, @"^\d+(\.\d+){2,3}$")) return;
            Version v;
            if (!Version.TryParse(name, out v)) return;
            list.Add(new KeyValuePair<Version, string>(v, exe));
        }

        static string MigrateData(string dir)
        {
            string local = Path.Combine(dir, @"data\phoenix\local");
            string srcLocal = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DiscordPhoenixData");
            string roam = Path.Combine(dir, @"data\phoenix\roaming");
            string srcRoam = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DiscordPhoenix");
            bool moved = false;
            if (Directory.Exists(srcLocal) && DirEmpty(local))
            {
                CopyTree(srcLocal, local, true);
                moved = true;
            }
            if (Directory.Exists(srcRoam) && DirEmpty(roam))
            {
                CopyTree(srcRoam, roam, false);
                moved = true;
            }
            try
            {
                string srcEngine = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "phoecord");
                string dstEngine = Path.Combine(dir, @"data\phoecord");
                Directory.CreateDirectory(dstEngine);
                foreach (string name in new string[] { "credentials.bin", "dev-token" })
                {
                    string s = Path.Combine(srcEngine, name);
                    string d = Path.Combine(dstEngine, name);
                    if (File.Exists(s) && !File.Exists(d))
                    {
                        File.Copy(s, d, false);
                        moved = true;
                    }
                }
            }
            catch { }
            return moved ? "Earlier Discord data copied" : "No earlier data to move";
        }

        static bool DirEmpty(string d)
        {
            return !Directory.Exists(d) || Directory.GetFileSystemEntries(d).Length == 0;
        }

        static void CopyTree(string src, string dst, bool skipRuntime)
        {
            try { Directory.CreateDirectory(dst); } catch { }
            foreach (string f in Directory.GetFiles(src))
            {
                string name = Path.GetFileName(f);
                if (skipRuntime && (name.Equals("app.lock", StringComparison.OrdinalIgnoreCase) || name.Equals("app.port", StringComparison.OrdinalIgnoreCase)))
                    continue;
                if (skipRuntime && name.StartsWith("startup-failure", StringComparison.OrdinalIgnoreCase))
                    continue;
                try { File.Copy(f, Path.Combine(dst, name), true); } catch { }
            }
            foreach (string d in Directory.GetDirectories(src))
            {
                string name = Path.GetFileName(d);
                if (skipRuntime && (name.Equals("logs", StringComparison.OrdinalIgnoreCase) || name.Equals("crashes", StringComparison.OrdinalIgnoreCase) || name.Equals("cache", StringComparison.OrdinalIgnoreCase)))
                    continue;
                CopyTree(d, Path.Combine(dst, name), false);
            }
        }

        static void CleanupOld()
        {
            try
            {
                string[] old =
                {
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Discord Phoenix (PhoeCord).lnk"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Discord Phoenix (PhoeCord).lnk")
                };
                foreach (string p in old) if (File.Exists(p)) File.Delete(p);
            }
            catch { }
            try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\DiscordPhoenixPhoeCord", false); } catch { }
            try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\PhoeCordPatched", false); } catch { }
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (k != null) k.DeleteValue("PhoeCord", false);
                }
            }
            catch { }
        }

        static void CreateShortcuts(string dir, bool freedom)
        {
            string name = freedom ? "FreedomPheonix" : "Discord";
            string target = Path.Combine(dir, "Discord.exe");
            string icon = target + ",0";
            if (freedom)
            {
                string fi = Path.Combine(dir, "freedom.ico");
                if (File.Exists(fi)) icon = fi + ",0";
            }
            else
            {
                string di = Path.Combine(dir, @"phoenix\DiscordPhoenix\app\app.ico");
                if (File.Exists(di)) icon = di + ",0";
            }
            string desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string programsDir = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
            foreach (string brand in new string[] { "Discord", "FreedomPheonix" })
            {
                DeleteOwnedShortcut(Path.Combine(desktopDir, brand + ".lnk"), dir);
                DeleteOwnedShortcut(Path.Combine(programsDir, brand + ".lnk"), dir);
            }
            MakeShortcut(Path.Combine(desktopDir, name + ".lnk"), target, dir, icon, name);
            MakeShortcut(Path.Combine(programsDir, name + ".lnk"), target, dir, icon, name);
        }

        static void DeleteOwnedShortcut(string lnkPath, string dir)
        {
            try
            {
                if (!File.Exists(lnkPath)) return;
                string target = ReadShortcutTarget(lnkPath);
                if (!string.IsNullOrEmpty(target) && target.StartsWith(dir + "\\", StringComparison.OrdinalIgnoreCase))
                    File.Delete(lnkPath);
            }
            catch { }
        }

        static string ReadShortcutTarget(string lnkPath)
        {
            object shell = null;
            object lnk = null;
            try
            {
                Type t = Type.GetTypeFromProgID("WScript.Shell");
                shell = Activator.CreateInstance(t);
                lnk = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
                object v = lnk.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, lnk, null);
                return v as string;
            }
            finally
            {
                if (lnk != null) Marshal.FinalReleaseComObject(lnk);
                if (shell != null) Marshal.FinalReleaseComObject(shell);
            }
        }

        public static void MakeShortcut(string lnkPath, string target, string workingDir, string iconLocation, string description)
        {
            object shell = null;
            object lnk = null;
            try
            {
                Type t = Type.GetTypeFromProgID("WScript.Shell");
                shell = Activator.CreateInstance(t);
                lnk = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
                Type lt = lnk.GetType();
                lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, lnk, new object[] { target });
                lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, lnk, new object[] { workingDir });
                lt.InvokeMember("IconLocation", BindingFlags.SetProperty, null, lnk, new object[] { iconLocation });
                lt.InvokeMember("Description", BindingFlags.SetProperty, null, lnk, new object[] { description });
                lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, lnk, null);
            }
            finally
            {
                if (lnk != null) Marshal.FinalReleaseComObject(lnk);
                if (shell != null) Marshal.FinalReleaseComObject(shell);
            }
        }

        static void WriteRegistry(string dir, bool freedom)
        {
            try
            {
                string name = freedom ? "FreedomPheonix" : "Discord";
                string iconPath = freedom ? Path.Combine(dir, "freedom.ico") : Path.Combine(dir, "Discord.exe");
                long bytes = 0;
                try
                {
                    foreach (string f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories)) bytes += new FileInfo(f).Length;
                }
                catch { }
                int sizeKb = (int)Math.Min(int.MaxValue, bytes / 1024);
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\DiscordApp"))
                {
                    k.SetValue("DisplayName", name);
                    k.SetValue("DisplayVersion", Options.AppVersion);
                    k.SetValue("Publisher", "izdl (https://github.com/Izdl)");
                    k.SetValue("URLInfoAbout", "https://github.com/Izdl");
                    k.SetValue("DisplayIcon", iconPath + ",0");
                    k.SetValue("InstallLocation", dir);
                    k.SetValue("UninstallString", "\"" + Path.Combine(dir, "Uninstall.exe") + "\"");
                    k.SetValue("QuietUninstallString", "\"" + Path.Combine(dir, "Uninstall.exe") + "\" /S");
                    k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    if (sizeKb > 0) k.SetValue("EstimatedSize", sizeKb, RegistryValueKind.DWord);
                    k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
                    k.SetValue("Comments", "Made by izdl - https://github.com/Izdl");
                }
            }
            catch (Exception ex)
            {
                Log("registry warning: " + ex.Message);
            }
        }

        static void KillInside(string dir)
        {
            string prefix = dir + "\\";
            bool killed = false;
            foreach (Process p in Process.GetProcesses())
            {
                try
                {
                    if (p.Id == Process.GetCurrentProcess().Id) continue;
                    string path = p.MainModule.FileName;
                    if (!string.IsNullOrEmpty(path) && path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    {
                        p.Kill();
                        killed = true;
                    }
                }
                catch { }
            }
            if (killed) Thread.Sleep(900);
        }

        public class CliResult
        {
            public int Exit;
            public string Output;
            public string Error;
            public string ShortError()
            {
                string e = (Error ?? "").Trim();
                if (e.Length == 0) e = (Output ?? "").Trim();
                if (e.Length > 400) e = e.Substring(e.Length - 400);
                return e;
            }
        }

        static CliResult Engine(string dir, string args, int timeoutMs)
        {
            string exe = Path.Combine(dir, @"engine\engine.exe");
            CliResult r = new CliResult();
            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = exe;
            psi.Arguments = args;
            psi.WorkingDirectory = dir;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.EnvironmentVariables["NO_COLOR"] = "1";
            using (Process p = new Process())
            {
                p.StartInfo = psi;
                p.Start();
                System.Threading.Tasks.Task<string> to = p.StandardOutput.ReadToEndAsync();
                System.Threading.Tasks.Task<string> te = p.StandardError.ReadToEndAsync();
                if (!p.WaitForExit(timeoutMs))
                {
                    try { p.Kill(); } catch { }
                    throw new Exception("The engine timed out on: " + args);
                }
                p.WaitForExit();
                r.Exit = p.ExitCode;
                r.Output = to.Result;
                r.Error = te.Result;
            }
            return r;
        }

        public static byte[] ReadBytesResource(string name)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                if (s == null) throw new Exception("Missing installer resource: " + name);
                using (MemoryStream ms = new MemoryStream())
                {
                    byte[] buf = new byte[65536];
                    int n;
                    while ((n = s.Read(buf, 0, buf.Length)) > 0) ms.Write(buf, 0, n);
                    return ms.ToArray();
                }
            }
        }

        public static string ReadTextResource(string name)
        {
            return Encoding.UTF8.GetString(ReadBytesResource(name));
        }

        public static void Log(string line)
        {
            try
            {
                File.AppendAllText(Path.Combine(Path.GetTempPath(), "DiscordSetup.log"),
                    DateTime.Now.ToString("s") + " " + line + "\r\n");
            }
            catch { }
        }

        public static void LogError(Exception ex)
        {
            Log("ERROR: " + ex.ToString());
        }

        public static void OpenApp(string dir)
        {
            Process.Start(new ProcessStartInfo(Path.Combine(dir, "Discord.exe"))
            {
                WorkingDirectory = dir,
                UseShellExecute = true
            });
        }
    }
}
