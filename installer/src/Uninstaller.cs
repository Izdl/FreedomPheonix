using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

[assembly: AssemblyTitle("FreedomPheonix Uninstall")]
[assembly: AssemblyDescription("FreedomPheonix Uninstall by izdl")]
[assembly: AssemblyProduct("FreedomPheonix")]
[assembly: AssemblyCompany("izdl")]
[assembly: AssemblyCopyright("Made by izdl - https://github.com/Izdl")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace DiscordSetup
{
    static class UninstallProgram
    {
        [STAThread]
        static int Main(string[] args)
        {
            bool silent = false;
            foreach (string a in args)
            {
                if (a.Equals("/S", StringComparison.OrdinalIgnoreCase) || a.Equals("/silent", StringComparison.OrdinalIgnoreCase))
                    silent = true;
            }
            string dir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            if (silent)
            {
                try
                {
                    UninstallCore.Run(dir, null);
                    return 0;
                }
                catch (Exception ex)
                {
                    try
                    {
                        File.AppendAllText(Path.Combine(Path.GetTempPath(), "DiscordUninstall.log"),
                            DateTime.Now.ToString("s") + " " + ex.ToString() + "\r\n");
                    }
                    catch { }
                    return 1;
                }
            }
            Application app = new Application();
            app.ShutdownMode = ShutdownMode.OnMainWindowClose;
            app.Run(new UninstallWindow(dir));
            return 0;
        }
    }

    static class UninstallCore
    {
        public static void Run(string dir, Action<string> status)
        {
            string full = Path.GetFullPath(dir).TrimEnd('\\');
            if (status != null) status("Closing Discord...");
            KillInside(full);

            if (status != null) status("Removing the local certificate...");
            try
            {
                string engine = Path.Combine(full, @"engine\engine.exe");
                if (File.Exists(engine))
                {
                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = engine;
                    psi.Arguments = "untrust";
                    psi.WorkingDirectory = full;
                    psi.UseShellExecute = false;
                    psi.CreateNoWindow = true;
                    psi.RedirectStandardOutput = true;
                    psi.RedirectStandardError = true;
                    psi.EnvironmentVariables["NO_COLOR"] = "1";
                    using (Process p = Process.Start(psi))
                    {
                        p.StandardOutput.ReadToEndAsync();
                        p.StandardError.ReadToEndAsync();
                        if (!p.WaitForExit(8000))
                        {
                            KillTree(p.Id);
                        }
                    }
                }
            }
            catch { }

            if (status != null) status("Removing shortcuts...");
            string desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string programsDir = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
            foreach (string brand in new string[] { "Discord", "FreedomPheonix" })
            {
                RemoveShortcutIfInside(Path.Combine(desktopDir, brand + ".lnk"), full);
                RemoveShortcutIfInside(Path.Combine(programsDir, brand + ".lnk"), full);
            }
            RemoveOldShortcuts();

            try
            {
                Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\DiscordApp", false);
            }
            catch { }
            try
            {
                Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\FreedomPheonix", false);
            }
            catch { }

            try
            {
                Registry.CurrentUser.DeleteSubKeyTree(@"Software\PhoeCordPatched", false);
            }
            catch { }

            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (k != null) k.DeleteValue("PhoeCord", false);
                }
            }
            catch { }

            try
            {
                string shared = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PhoeCord-Portable");
                if (Directory.Exists(shared)) Directory.Delete(shared, true);
            }
            catch { }

            if (status != null) status("Removing files...");
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = "cmd.exe";
                psi.Arguments = "/c ping 127.0.0.1 -n 3 >nul & rmdir /s /q \"" + full + "\"";
                psi.WorkingDirectory = Path.GetTempPath();
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                Process.Start(psi);
            }
            catch { }
        }

        static void KillTree(int pid)
        {
            try
            {
                ProcessStartInfo k = new ProcessStartInfo();
                k.FileName = "taskkill.exe";
                k.Arguments = "/PID " + pid + " /T /F";
                k.UseShellExecute = false;
                k.CreateNoWindow = true;
                k.RedirectStandardOutput = true;
                k.RedirectStandardError = true;
                using (Process t = Process.Start(k))
                {
                    t.StandardOutput.ReadToEnd();
                    t.StandardError.ReadToEnd();
                    t.WaitForExit(4000);
                }
            }
            catch { }
            try
            {
                Process p = Process.GetProcessById(pid);
                p.Kill();
            }
            catch { }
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
            if (killed) Thread.Sleep(800);
        }

        static void RemoveOldShortcuts()
        {
            try
            {
                string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Discord Phoenix (PhoeCord).lnk");
                if (File.Exists(d)) File.Delete(d);
                string s = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Discord Phoenix (PhoeCord).lnk");
                if (File.Exists(s)) File.Delete(s);
            }
            catch { }
        }

        static void RemoveShortcutIfInside(string lnkPath, string dir)
        {
            try
            {
                if (!File.Exists(lnkPath)) return;
                string target = ReadShortcutTarget(lnkPath);
                if (!string.IsNullOrEmpty(target) &&
                    target.StartsWith(dir + "\\", StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(lnkPath);
                }
            }
            catch { }
        }

        public static string ReadShortcutTarget(string lnkPath)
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
    }

    class UninstallWindow : Window
    {
        static readonly SolidColorBrush Bg0 = Solid("FF0C0F16");
        static readonly SolidColorBrush Bg1 = Solid("FF151A27");
        static readonly SolidColorBrush Panel = Solid("FF161B29");
        static readonly SolidColorBrush EdgeBrush = Solid("22FFFFFF");
        static readonly SolidColorBrush TextMain = Solid("FFF2F3F5");
        static readonly SolidColorBrush TextMuted = Solid("FF9CA3B8");
        static readonly SolidColorBrush TextDim = Solid("FF6E768B");
        static readonly SolidColorBrush Danger = Solid("FFDA373C");
        static readonly SolidColorBrush DangerHover = Solid("FFE5484D");
        static readonly SolidColorBrush Blurple = Solid("FF5865F2");

        readonly string _dir;
        readonly string _name;
        Button _cancel;
        Button _remove;
        TextBlock _status;
        bool _working;

        static SolidColorBrush Solid(string hex)
        {
            Color c = (Color)ColorConverter.ConvertFromString("#" + hex);
            SolidColorBrush b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        static BitmapImage LoadLogo(bool freedom)
        {
            string res = freedom ? "freedom-logo.png" : "logo.png";
            using (Stream s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(res))
            {
                if (s == null) return null;
                BitmapImage bi = new BitmapImage();
                bi.BeginInit();
                bi.CacheOption = BitmapCacheOption.OnLoad;
                bi.StreamSource = s;
                bi.EndInit();
                bi.Freeze();
                return bi;
            }
        }

        public UninstallWindow(string dir)
        {
            _dir = dir;
            bool freedom = false;
            try
            {
                string sp = Path.Combine(dir, "style.txt");
                if (File.Exists(sp)) freedom = File.ReadAllText(sp).Trim().ToLowerInvariant() == "freedom";
            }
            catch { }
            _name = freedom ? "FreedomPheonix" : "Discord";
            Title = "Uninstall " + _name;
            try { Icon = LoadLogo(freedom); } catch { }
            Width = 540;
            Height = 350;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;

            Border shell = new Border();
            shell.Margin = new Thickness(20);
            shell.CornerRadius = new CornerRadius(16);
            LinearGradientBrush bg = new LinearGradientBrush();
            bg.StartPoint = new Point(0, 0);
            bg.EndPoint = new Point(1, 1);
            bg.GradientStops.Add(new GradientStop(Bg0.Color, 0));
            bg.GradientStops.Add(new GradientStop(Bg1.Color, 1));
            shell.Background = bg;
            shell.BorderBrush = EdgeBrush;
            shell.BorderThickness = new Thickness(1);
            DropShadowEffect fx = new DropShadowEffect();
            fx.BlurRadius = 28;
            fx.ShadowDepth = 0;
            fx.Opacity = 0.55;
            fx.Color = Colors.Black;
            shell.Effect = fx;

            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(52) });
            shell.Child = root;

            StackPanel content = new StackPanel();
            content.Margin = new Thickness(28, 24, 28, 0);

            TextBlock small = TextBlock(_name, 12, Blurple, true);
            content.Children.Add(small);

            TextBlock credit = TextBlock("Made by izdl  ·  github.com/Izdl", 10.5, TextDim, false);
            credit.Margin = new Thickness(0, 2, 0, 0);
            content.Children.Add(credit);

            TextBlock heading = TextBlock("Remove " + _name + " from this PC?", 23, TextMain, true);
            heading.Margin = new Thickness(0, 8, 0, 0);
            content.Children.Add(heading);

            TextBlock desc = TextBlock("This removes the app, its plugins, shortcuts, uninstall entry and local login data. Your Vencord settings file is not touched.", 12.5, TextMuted, false);
            desc.TextWrapping = TextWrapping.Wrap;
            desc.LineHeight = 19;
            desc.Margin = new Thickness(0, 10, 0, 0);
            content.Children.Add(desc);

            Border pathBox = new Border();
            pathBox.CornerRadius = new CornerRadius(8);
            pathBox.Background = Solid("FF10141F");
            pathBox.BorderBrush = Solid("14FFFFFF");
            pathBox.BorderThickness = new Thickness(1);
            pathBox.Padding = new Thickness(10, 7, 10, 7);
            pathBox.Margin = new Thickness(0, 14, 0, 0);
            TextBlock pathText = TextBlock(_dir, 11.5, TextDim, false);
            pathText.TextTrimming = TextTrimming.CharacterEllipsis;
            pathBox.Child = pathText;
            content.Children.Add(pathBox);

            _status = TextBlock("", 12, TextMuted, false);
            _status.Margin = new Thickness(0, 14, 0, 0);
            content.Children.Add(_status);

            Grid.SetRow(content, 0);
            root.Children.Add(content);

            Grid footer = new Grid();
            footer.Margin = new Thickness(28, 0, 28, 14);
            StackPanel right = new StackPanel();
            right.Orientation = Orientation.Horizontal;
            right.HorizontalAlignment = HorizontalAlignment.Right;
            right.VerticalAlignment = VerticalAlignment.Center;

            _cancel = MakeButton("Keep Discord", Brushes.Transparent, Solid("1AFFFFFF"), Solid("FFD5D9E6"), Solid("33FFFFFF"), 8, 12.5, new Thickness(16, 9, 16, 9), false);
            _cancel.Click += delegate { Close(); };
            right.Children.Add(_cancel);

            _remove = MakeButton("Uninstall", Danger, DangerHover, Brushes.White, Brushes.Transparent, 8, 12.5, new Thickness(18, 9, 16, 9), true);
            _remove.Margin = new Thickness(10, 0, 0, 0);
            _remove.Click += delegate { StartUninstall(); };
            right.Children.Add(_remove);

            footer.Children.Add(right);
            Grid.SetRow(footer, 1);
            root.Children.Add(footer);

            Content = shell;
        }

        void StartUninstall()
        {
            if (_working) return;
            _working = true;
            _cancel.IsEnabled = false;
            _remove.IsEnabled = false;
            _status.Text = "Removing Discord...";
            _status.Foreground = TextMuted;
            Thread t = new Thread(delegate ()
            {
                try
                {
                    UninstallCore.Run(_dir, delegate (string s)
                    {
                        Dispatcher.BeginInvoke(new Action(delegate () { _status.Text = s; }));
                    });
                    Thread.Sleep(600);
                    Dispatcher.BeginInvoke(new Action(delegate () { Close(); }));
                }
                catch (Exception ex)
                {
                    Dispatcher.BeginInvoke(new Action(delegate ()
                    {
                        _status.Text = "Could not remove everything: " + ex.Message;
                        _status.Foreground = Solid("FFF08A8A");
                        _working = false;
                        _cancel.IsEnabled = true;
                        _cancel.Content = "Close";
                    }));
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        static TextBlock TextBlock(string text, double size, Brush color, bool semibold)
        {
            TextBlock t = new TextBlock();
            t.Text = text;
            t.FontSize = size;
            t.Foreground = color;
            t.FontFamily = new FontFamily("Segoe UI");
            t.FontWeight = semibold ? FontWeights.SemiBold : FontWeights.Normal;
            TextOptions.SetTextFormattingMode(t, TextFormattingMode.Display);
            return t;
        }

        static Button MakeButton(string text, Brush bg, Brush hover, Brush fg, Brush border, double radius, double fontSize, Thickness padding, bool semibold)
        {
            Button b = new Button();
            b.Background = bg;
            b.Foreground = fg;
            b.BorderBrush = border;
            b.BorderThickness = new Thickness(1);
            b.Padding = padding;
            b.Cursor = Cursors.Hand;
            b.FocusVisualStyle = null;
            b.Content = TextBlock(text, fontSize, fg, semibold);
            ControlTemplate t = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.Name = "bd";
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            bd.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            bd.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            bd.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            t.VisualTree = bd;
            Trigger tg = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            tg.Setters.Add(new Setter(Border.BackgroundProperty, hover, "bd"));
            t.Triggers.Add(tg);
            Trigger tg2 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            tg2.Setters.Add(new Setter(UIElement.OpacityProperty, 0.4, "bd"));
            t.Triggers.Add(tg2);
            b.Template = t;
            return b;
        }
    }
}
