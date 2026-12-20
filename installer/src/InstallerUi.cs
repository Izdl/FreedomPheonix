using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Ellipse = System.Windows.Shapes.Ellipse;

namespace DiscordSetup
{
    static class Ui
    {
        public static readonly FontFamily Font = new FontFamily("Segoe UI");
        public static readonly FontFamily IconFont = new FontFamily("Segoe MDL2 Assets");

        public static readonly SolidColorBrush TextMain = Solid("#F2F3F5");
        public static readonly SolidColorBrush TextSecondary = Solid("#C5CAD9");
        public static readonly SolidColorBrush TextMuted = Solid("#9AA2B6");
        public static readonly SolidColorBrush TextDim = Solid("#6D758A");
        public static readonly SolidColorBrush Blurple = Solid("#5865F2");
        public static readonly SolidColorBrush BlurpleHover = Solid("#6B77FF");
        public static readonly SolidColorBrush BlurpleHi = Solid("#93A0FF");
        public static readonly SolidColorBrush Card = Solid("#141A28");
        public static readonly SolidColorBrush CardBorder = Solid("#1FFFFFFF");
        public static readonly SolidColorBrush RowLine = Solid("#12FFFFFF");
        public static readonly SolidColorBrush Inset = Solid("#0D121E");
        public static readonly SolidColorBrush ListBg = Solid("#101522");
        public static readonly SolidColorBrush BorderStrong = Solid("#4A5368");
        public static readonly SolidColorBrush HoverSoft = Solid("#16FFFFFF");
        public static readonly SolidColorBrush Green = Solid("#3BA55D");
        public static readonly SolidColorBrush GreenText = Solid("#6EE7A0");
        public static readonly SolidColorBrush GreenSoft = Solid("#15311F");
        public static readonly SolidColorBrush GreenBorder = Solid("#2C6442");
        public static readonly SolidColorBrush DotIdle = Solid("#242C3F");
        public static readonly SolidColorBrush TrackOff = Solid("#2A3144");
        public static readonly SolidColorBrush Red = Solid("#F08A8A");
        public static readonly SolidColorBrush BadgeBlueBg = Solid("#1C2848");
        public static readonly SolidColorBrush BadgeBlueFg = Solid("#9FB2FF");
        public static readonly SolidColorBrush BadgeExtraBg = Solid("#2B2244");
        public static readonly SolidColorBrush BadgeExtraFg = Solid("#C9B8FF");
        public static readonly SolidColorBrush BadgeRedBg = Solid("#2D1B1F");
        public static readonly SolidColorBrush BadgeRedFg = Solid("#F09A9A");
        public static readonly SolidColorBrush PillIdleBg = Solid("#171D2B");
        public static readonly SolidColorBrush PillActiveBg = Solid("#2B3566");
        public static readonly SolidColorBrush PillActiveFg = Solid("#DCE2FF");

        static BitmapImage _logo, _freedomLogo;

        public static SolidColorBrush Solid(string hex)
        {
            Color c = (Color)ColorConverter.ConvertFromString(hex);
            SolidColorBrush b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        public static BitmapImage LogoBitmap(bool freedom)
        {
            BitmapImage cached = freedom ? _freedomLogo : _logo;
            if (cached == null)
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
                    if (freedom) _freedomLogo = bi; else _logo = bi;
                    cached = bi;
                }
            }
            return cached;
        }

        public static Image Logo(double size, bool freedom)
        {
            Image img = new Image();
            img.Source = LogoBitmap(freedom);
            img.Width = size;
            img.Height = size;
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
            return img;
        }

        public static TextBlock Text(string text, double size, Brush color, bool semibold = false, bool bold = false)
        {
            TextBlock t = new TextBlock();
            t.Text = text;
            t.FontSize = size;
            t.Foreground = color;
            t.FontFamily = Font;
            t.FontWeight = bold ? FontWeights.Bold : (semibold ? FontWeights.SemiBold : FontWeights.Normal);
            TextOptions.SetTextFormattingMode(t, TextFormattingMode.Display);
            return t;
        }

        public static Border Pill(string text, Brush fg, Brush bg)
        {
            Border b = new Border();
            b.CornerRadius = new CornerRadius(9);
            b.Background = bg;
            b.Padding = new Thickness(9, 3, 9, 4);
            b.VerticalAlignment = VerticalAlignment.Center;
            b.Child = Text(text, 10.5, fg, true);
            return b;
        }

        public static Button MakeButton(string text, Brush bg, Brush hover, Brush fg, Brush border, double radius, double fontSize, Thickness padding, bool semibold, double borderThickness)
        {
            Button b = new Button();
            b.Background = bg;
            b.Foreground = fg;
            b.BorderBrush = border;
            b.BorderThickness = new Thickness(borderThickness);
            b.Padding = padding;
            b.Cursor = Cursors.Hand;
            b.FocusVisualStyle = null;
            b.Content = Text(text, fontSize, fg, semibold);
            ControlTemplate t = new ControlTemplate(typeof(System.Windows.Controls.Button));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.Name = "bd";
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            bd.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            bd.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            bd.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
            bd.SetValue(Border.SnapsToDevicePixelsProperty, true);
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            t.VisualTree = bd;
            Trigger tg = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            tg.Setters.Add(new Setter(Border.BackgroundProperty, hover, "bd"));
            t.Triggers.Add(tg);
            Trigger tg2 = new Trigger { Property = Button.IsPressedProperty, Value = true };
            tg2.Setters.Add(new Setter(UIElement.OpacityProperty, 0.82, "bd"));
            t.Triggers.Add(tg2);
            Trigger tg3 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            tg3.Setters.Add(new Setter(UIElement.OpacityProperty, 0.42, "bd"));
            t.Triggers.Add(tg3);
            b.Template = t;
            return b;
        }
    }

    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            Options o = Options.Parse(args);
            if (o.Silent)
            {
                try
                {
                    InstallerCore.Run(o, null, null);
                    return 0;
                }
                catch (Exception ex)
                {
                    InstallerCore.LogError(ex);
                    return 1;
                }
            }
            try
            {
                Application app = new Application();
                app.ShutdownMode = ShutdownMode.OnMainWindowClose;
                app.Run(new InstallerWindow(o));
                return 0;
            }
            catch (Exception ex)
            {
                InstallerCore.LogError(ex);
                MessageBox.Show("Discord Setup could not start:\n\n" + ex.Message, "Discord Setup", MessageBoxButton.OK, MessageBoxImage.Error);
                return 1;
            }
        }
    }

    class PluginRowUi
    {
        public CatalogPlugin Plugin;
        public Border Root;
        public Border Track;
        public Ellipse Thumb;
    }

    class InstallerWindow : Window
    {
        readonly Options _opts;
        readonly VencordInfo _vencord;
        Grid _host;
        Grid _pageWelcome, _pagePlugins, _pageProgress, _pageDone;

        // Welcome
        Button _installBtn;
        Border _termsBox;
        TextBlock _termsCheck;
        bool _termsAccepted;

        // Plugins
        readonly List<PluginRowUi> _rows = new List<PluginRowUi>();
        readonly List<Border> _filterPills = new List<Border>();
        readonly Dictionary<string, TextBlock> _filterTexts = new Dictionary<string, TextBlock>();
        readonly Dictionary<string, Border> _filterByKey = new Dictionary<string, Border>();
        string _filter = "all";
        TextBox _search;
        TextBlock _searchPlaceholder;
        TextBlock _emptyLabel;
        TextBlock _selectedValue;
        TextBlock _selectedFooter;

        // Progress
        TextBlock _statusText;
        TextBlock _progressPct;
        Border _progressTrack;
        Border _progressFill;
        readonly Border[] _stepDots = new Border[6];
        readonly TextBlock[] _stepChecks = new TextBlock[6];
        readonly TextBlock[] _stepLabels = new TextBlock[6];
        readonly TextBlock[] _stepDetails = new TextBlock[6];
        DispatcherTimer _timer;
        double _shownPercent;
        double _targetPercent;
        int _activeStep = -1;
        bool _installing;
        bool _busy;

        // Done
        StackPanel _doneSummary;
        InstallResult _result;

        // Style
        string _style;
        readonly Dictionary<string, Border> _stylePills = new Dictionary<string, Border>();
        readonly Dictionary<string, TextBlock> _stylePillTexts = new Dictionary<string, TextBlock>();
        Image _miniLogo;
        TextBlock _titleBarText;
        Image _welcomeLogo;
        TextBlock _welcomeTitle;
        Button _pluginsInstallBtn;
        TextBlock _doneTitle;

        bool Freedom { get { return _style == "freedom"; } }

        public InstallerWindow(Options opts)
        {
            _opts = opts;
            _style = string.Equals(opts.Style, "discord", StringComparison.OrdinalIgnoreCase) ? "discord" : "freedom";
            VencordInfo vi = InstallerCore.DetectVencord(Catalog.Items);
            _vencord = vi;
            ApplyPreviousSelection(_opts.Dir);

            Title = Freedom ? "FreedomPheonix Installer" : "Discord Setup";
            Width = 1040;
            Height = 730;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            Style tipStyle = new Style(typeof(ToolTip));
            tipStyle.Setters.Add(new Setter(Control.BackgroundProperty, Ui.Solid("#1C2336")));
            tipStyle.Setters.Add(new Setter(Control.ForegroundProperty, Ui.TextMain));
            tipStyle.Setters.Add(new Setter(Control.BorderBrushProperty, Ui.Solid("#33FFFFFF")));
            tipStyle.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
            tipStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(9, 6, 9, 7)));
            tipStyle.Setters.Add(new Setter(Control.FontFamilyProperty, Ui.Font));
            tipStyle.Setters.Add(new Setter(Control.FontSizeProperty, 11.5));
            Resources.Add(typeof(ToolTip), tipStyle);

            BuildShell();
            ApplyStyle();

            if (_opts.Preview != null) SetupPreview();
            else ShowPage(0);
        }

        void ApplyStyle()
        {
            bool f = Freedom;
            string name = f ? "FreedomPheonix" : "Discord";
            if (_miniLogo != null) _miniLogo.Source = Ui.LogoBitmap(f);
            if (_titleBarText != null) _titleBarText.Text = f ? "FreedomPheonix Installer by izdl" : "Discord Setup by izdl";
            if (_welcomeLogo != null) _welcomeLogo.Source = Ui.LogoBitmap(f);
            if (_welcomeTitle != null) _welcomeTitle.Text = name;
            if (_installBtn != null && _installBtn.Content is TextBlock) ((TextBlock)_installBtn.Content).Text = "Install " + name + "  →";
            if (_pluginsInstallBtn != null && _pluginsInstallBtn.Content is TextBlock) ((TextBlock)_pluginsInstallBtn.Content).Text = "Install " + name + "  →";
            if (_doneTitle != null) _doneTitle.Text = f ? "FreedomPheonix is ready" : "Discord is ready";
            Title = f ? "FreedomPheonix Installer" : "Discord Setup";
            try { Icon = Ui.LogoBitmap(f); } catch { }
            foreach (KeyValuePair<string, Border> kv in _stylePills)
            {
                bool active = kv.Key == _style;
                kv.Value.Background = active ? Ui.PillActiveBg : Ui.Inset;
                kv.Value.BorderBrush = active ? Ui.Blurple : Ui.CardBorder;
                TextBlock t = _stylePillTexts[kv.Key];
                t.Foreground = active ? Ui.PillActiveFg : Ui.TextMuted;
            }
        }

        Border StylePill(string key, string label)
        {
            Border b = new Border();
            b.CornerRadius = new CornerRadius(8);
            b.Background = Ui.Inset;
            b.BorderBrush = Ui.CardBorder;
            b.BorderThickness = new Thickness(1);
            b.Padding = new Thickness(13, 5, 13, 6);
            b.Margin = new Thickness(8, 0, 0, 0);
            b.Cursor = Cursors.Hand;
            b.ToolTip = "Changes the app name and logo for the installed app and its shortcuts.";
            TextBlock t = Ui.Text(label, 11.5, Ui.TextMuted, true);
            b.Child = t;
            b.MouseLeftButtonUp += delegate { _style = key; ApplyStyle(); };
            _stylePills[key] = b;
            _stylePillTexts[key] = t;
            return b;
        }

        // Pre-select only the plugins that were on in an earlier PhoeCord config.
        // On a first install nothing is selected.
        void ApplyPreviousSelection(string dir)
        {
            HashSet<string> prev = InstallerCore.ReadPreviousSelection(dir);
            if (prev == null) return;
            foreach (CatalogPlugin p in Catalog.Items)
            {
                if (p.Available && !string.IsNullOrEmpty(p.EngineId))
                    p.Enabled = prev.Contains(p.EngineId);
            }
        }

        void BuildShell()
        {
            Border shell = new Border();
            shell.Margin = new Thickness(20);
            shell.CornerRadius = new CornerRadius(18);
            LinearGradientBrush bg = new LinearGradientBrush();
            bg.StartPoint = new Point(0, 0);
            bg.EndPoint = new Point(1, 1);
            bg.GradientStops.Add(new GradientStop(Ui.Solid("#0A0D15").Color, 0));
            bg.GradientStops.Add(new GradientStop(Ui.Solid("#0F1320").Color, 0.55));
            bg.GradientStops.Add(new GradientStop(Ui.Solid("#171C31").Color, 1));
            shell.Background = bg;
            shell.BorderBrush = Ui.Solid("#2AFFFFFF");
            shell.BorderThickness = new Thickness(1);
            DropShadowEffect fx = new DropShadowEffect();
            fx.BlurRadius = 38;
            fx.ShadowDepth = 0;
            fx.Opacity = 0.6;
            fx.Color = Colors.Black;
            shell.Effect = fx;

            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(46) });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            shell.Child = root;

            Grid titleBar = new Grid();
            titleBar.Background = Brushes.Transparent;
            titleBar.Margin = new Thickness(22, 0, 14, 0);
            titleBar.MouseLeftButtonDown += delegate (object s, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    try { DragMove(); } catch { }
                }
            };
            StackPanel left = new StackPanel();
            left.Orientation = Orientation.Horizontal;
            left.VerticalAlignment = VerticalAlignment.Center;
            Image mini = Ui.Logo(19, Freedom);
            _miniLogo = mini;
            mini.VerticalAlignment = VerticalAlignment.Center;
            left.Children.Add(mini);
            TextBlock tt = Ui.Text("FreedomPheonix Installer by izdl", 12, Ui.TextSecondary, true);
            _titleBarText = tt;
            tt.VerticalAlignment = VerticalAlignment.Center;
            tt.Margin = new Thickness(9, 1, 0, 0);
            left.Children.Add(tt);
            titleBar.Children.Add(left);

            StackPanel right = new StackPanel();
            right.Orientation = Orientation.Horizontal;
            right.HorizontalAlignment = HorizontalAlignment.Right;
            right.VerticalAlignment = VerticalAlignment.Center;
            right.Children.Add(TitleButton("–", false, delegate { if (!_busy) WindowState = WindowState.Minimized; }));
            Border close = TitleButton("✕", true, delegate { if (!_busy) Close(); });
            close.Margin = new Thickness(2, 0, 0, 0);
            right.Children.Add(close);
            titleBar.Children.Add(right);
            Grid.SetRow(titleBar, 0);
            root.Children.Add(titleBar);

            _host = new Grid();
            _pageWelcome = BuildWelcome();
            _pagePlugins = BuildPlugins();
            _pageProgress = BuildProgress();
            _pageDone = BuildDone();
            _host.Children.Add(_pageWelcome);
            _host.Children.Add(_pagePlugins);
            _host.Children.Add(_pageProgress);
            _host.Children.Add(_pageDone);
            Grid.SetRow(_host, 1);
            root.Children.Add(_host);

            Content = shell;
        }

        Border TitleButton(string glyph, bool dangerHover, Action onClick)
        {
            Border b = new Border();
            b.Width = 34;
            b.Height = 28;
            b.CornerRadius = new CornerRadius(7);
            b.Background = Brushes.Transparent;
            b.Cursor = Cursors.Hand;
            TextBlock g = Ui.Text(glyph, 11, Ui.TextMuted, false);
            g.HorizontalAlignment = HorizontalAlignment.Center;
            g.VerticalAlignment = VerticalAlignment.Center;
            b.Child = g;
            b.MouseEnter += delegate { b.Background = dangerHover ? Ui.Solid("#33DA373C") : Ui.HoverSoft; g.Foreground = dangerHover ? Brushes.White : Ui.TextMain; };
            b.MouseLeave += delegate { b.Background = Brushes.Transparent; g.Foreground = Ui.TextMuted; };
            b.MouseLeftButtonDown += delegate (object s, MouseButtonEventArgs e) { e.Handled = true; };
            b.MouseLeftButtonUp += delegate (object s, MouseButtonEventArgs e) { e.Handled = true; onClick(); };
            return b;
        }

        void ShowPage(int index)
        {
            _pageWelcome.Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed;
            _pagePlugins.Visibility = index == 1 ? Visibility.Visible : Visibility.Collapsed;
            _pageProgress.Visibility = index == 2 ? Visibility.Visible : Visibility.Collapsed;
            _pageDone.Visibility = index == 3 ? Visibility.Visible : Visibility.Collapsed;
            if (index == 2) StartTimer();
            else StopTimer();
        }

        // ---------------------------------------------------------------- Welcome

        Grid BuildWelcome()
        {
            Grid page = new Grid();
            page.Margin = new Thickness(48, 0, 48, 26);
            StackPanel sp = new StackPanel();
            sp.VerticalAlignment = VerticalAlignment.Center;
            page.Children.Add(sp);

            Grid hero = new Grid();
            hero.Height = 122;
            Ellipse glow = new Ellipse();
            glow.Width = 196;
            glow.Height = 196;
            RadialGradientBrush rg = new RadialGradientBrush();
            rg.GradientStops.Add(new GradientStop(Color.FromArgb(105, 88, 101, 242), 0));
            rg.GradientStops.Add(new GradientStop(Color.FromArgb(40, 88, 101, 242), 0.55));
            rg.GradientStops.Add(new GradientStop(Color.FromArgb(0, 88, 101, 242), 1));
            glow.Fill = rg;
            glow.HorizontalAlignment = HorizontalAlignment.Center;
            glow.VerticalAlignment = VerticalAlignment.Center;
            hero.Children.Add(glow);
            Image logo = Ui.Logo(90, Freedom);
            _welcomeLogo = logo;
            logo.HorizontalAlignment = HorizontalAlignment.Center;
            logo.VerticalAlignment = VerticalAlignment.Center;
            hero.Children.Add(logo);
            sp.Children.Add(hero);

            TextBlock title = Ui.Text(Freedom ? "FreedomPheonix" : "Discord", 44, Ui.TextMain, false, true);
            _welcomeTitle = title;
            title.HorizontalAlignment = HorizontalAlignment.Center;
            title.Margin = new Thickness(0, -4, 0, 0);
            sp.Children.Add(title);

            TextBlock sub = Ui.Text("Phoenix, with plugins built in.", 15.5, Ui.TextMuted, false);
            sub.HorizontalAlignment = HorizontalAlignment.Center;
            sub.Margin = new Thickness(0, 4, 0, 0);
            sp.Children.Add(sub);

            sp.Children.Add(CreditLine(8));

            StackPanel styleRow = new StackPanel();
            styleRow.Orientation = Orientation.Horizontal;
            styleRow.HorizontalAlignment = HorizontalAlignment.Center;
            styleRow.Margin = new Thickness(0, 10, 0, 0);
            TextBlock styleLabel = Ui.Text("Style", 11.5, Ui.TextDim, false);
            styleLabel.VerticalAlignment = VerticalAlignment.Center;
            styleRow.Children.Add(styleLabel);
            styleRow.Children.Add(StylePill("freedom", "FreedomPheonix"));
            styleRow.Children.Add(StylePill("discord", "Discord"));
            sp.Children.Add(styleRow);

            Grid cards = new Grid();
            cards.Margin = new Thickness(0, 22, 0, 0);
            cards.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            cards.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            cards.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Border c1 = FeatureCard("\uE896", Ui.BlurpleHi, Ui.Solid("#1C2447"), "Phoenix, included", "Discord Phoenix 2.0.101989 is bundled in this installer. Nothing else to download.");
            Border c2 = FeatureCard("\uE71D", Ui.BadgeExtraFg, Ui.Solid("#252047"), "167 Vencord plugins", "All of Vencord's plugin list with one-click setup. 123 work on Phoenix.");
            Border c3 = FeatureCard("\uE72E", Ui.GreenText, Ui.Solid("#153223"), "Clean, per-user install", "One folder in your user profile. No admin rights needed.");
            c2.Margin = new Thickness(10, 0, 10, 0);
            Grid.SetColumn(c1, 0);
            Grid.SetColumn(c2, 1);
            Grid.SetColumn(c3, 2);
            cards.Children.Add(c1);
            cards.Children.Add(c2);
            cards.Children.Add(c3);
            sp.Children.Add(cards);

            string installDir = Path.GetFullPath(_opts.Dir);
            StackPanel pathRow = new StackPanel();
            pathRow.Orientation = Orientation.Horizontal;
            pathRow.HorizontalAlignment = HorizontalAlignment.Center;
            pathRow.Margin = new Thickness(0, 16, 0, 0);
            TextBlock pl = Ui.Text("Install location", 11.5, Ui.TextDim, false);
            pl.VerticalAlignment = VerticalAlignment.Center;
            pathRow.Children.Add(pl);
            Border pathPill = new Border();
            pathPill.CornerRadius = new CornerRadius(7);
            pathPill.Background = Ui.Inset;
            pathPill.BorderBrush = Ui.CardBorder;
            pathPill.BorderThickness = new Thickness(1);
            pathPill.Padding = new Thickness(9, 4, 9, 5);
            pathPill.Margin = new Thickness(8, 0, 0, 0);
            pathPill.Child = Ui.Text(installDir, 11.5, Ui.TextSecondary, false);
            pathRow.Children.Add(pathPill);
            sp.Children.Add(pathRow);

            Border terms = new Border();
            terms.CornerRadius = new CornerRadius(10);
            terms.Background = Ui.Solid("#111726");
            terms.BorderBrush = Ui.CardBorder;
            terms.BorderThickness = new Thickness(1);
            terms.Padding = new Thickness(12, 9, 10, 9);
            terms.Margin = new Thickness(0, 14, 0, 0);
            Grid tg = new Grid();
            tg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            tg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            tg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _termsBox = new Border();
            _termsBox.Width = 20;
            _termsBox.Height = 20;
            _termsBox.CornerRadius = new CornerRadius(6);
            _termsBox.Background = Brushes.Transparent;
            _termsBox.BorderBrush = Ui.BorderStrong;
            _termsBox.BorderThickness = new Thickness(1.5);
            _termsBox.Cursor = Cursors.Hand;
            _termsBox.VerticalAlignment = VerticalAlignment.Center;
            _termsCheck = Ui.Text("✓", 11.5, Brushes.White, false, true);
            _termsCheck.HorizontalAlignment = HorizontalAlignment.Center;
            _termsCheck.VerticalAlignment = VerticalAlignment.Center;
            _termsCheck.Visibility = Visibility.Collapsed;
            _termsBox.Child = _termsCheck;
            _termsBox.MouseLeftButtonUp += delegate { ToggleTerms(); };
            Grid.SetColumn(_termsBox, 0);
            tg.Children.Add(_termsBox);
            TextBlock termsText = Ui.Text("I understand this is an unofficial build and accept the risk, including a possible Discord account ban.", 11.8, Ui.TextSecondary, false);
            termsText.TextWrapping = TextWrapping.Wrap;
            termsText.VerticalAlignment = VerticalAlignment.Center;
            termsText.Margin = new Thickness(10, 0, 8, 0);
            Grid.SetColumn(termsText, 1);
            tg.Children.Add(termsText);
            Button termsBtn = Ui.MakeButton("Terms & notices", Brushes.Transparent, Ui.HoverSoft, Ui.BlurpleHi, Brushes.Transparent, 7, 11.8, new Thickness(9, 6, 9, 6), true, 0);
            termsBtn.VerticalAlignment = VerticalAlignment.Center;
            termsBtn.Click += delegate { ShowTerms(); };
            Grid.SetColumn(termsBtn, 2);
            tg.Children.Add(termsBtn);
            terms.Child = tg;
            sp.Children.Add(terms);

            Grid foot = new Grid();
            foot.Margin = new Thickness(0, 16, 0, 0);
            Button cancel = Ui.MakeButton("Cancel", Brushes.Transparent, Ui.HoverSoft, Ui.TextMuted, Brushes.Transparent, 9, 12.5, new Thickness(14, 10, 14, 10), false, 0);
            cancel.HorizontalAlignment = HorizontalAlignment.Left;
            cancel.VerticalAlignment = VerticalAlignment.Center;
            cancel.Click += delegate { if (!_busy) Close(); };
            foot.Children.Add(cancel);
            _installBtn = Ui.MakeButton("Install Discord  →", Ui.Blurple, Ui.BlurpleHover, Brushes.White, Brushes.Transparent, 10, 13.5, new Thickness(24, 11, 22, 11), true, 0);
            _installBtn.HorizontalAlignment = HorizontalAlignment.Right;
            _installBtn.IsEnabled = false;
            _installBtn.Click += delegate { StartInstall(); };
            foot.Children.Add(_installBtn);
            sp.Children.Add(foot);
            return page;
        }

        TextBlock CreditLine(double topMargin)
        {
            TextBlock credit = Ui.Text("Made by izdl  ·  github.com/Izdl", 12.5, Ui.BlurpleHi, true);
            credit.HorizontalAlignment = HorizontalAlignment.Center;
            credit.Margin = new Thickness(0, topMargin, 0, 0);
            credit.Cursor = Cursors.Hand;
            credit.ToolTip = InstallerCore.AuthorUrl;
            credit.MouseLeftButtonUp += delegate
            {
                try { Process.Start(new ProcessStartInfo(InstallerCore.AuthorUrl) { UseShellExecute = true }); }
                catch { }
            };
            return credit;
        }

        Border FeatureCard(string glyph, Brush glyphFg, Brush glyphBg, string title, string desc)
        {
            Border card = new Border();
            card.CornerRadius = new CornerRadius(12);
            card.Background = Ui.Card;
            card.BorderBrush = Ui.CardBorder;
            card.BorderThickness = new Thickness(1);
            card.Padding = new Thickness(14, 14, 12, 12);
            card.MinHeight = 92;
            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(42) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Border ib = new Border();
            ib.Width = 36;
            ib.Height = 36;
            ib.CornerRadius = new CornerRadius(10);
            ib.Background = glyphBg;
            ib.HorizontalAlignment = HorizontalAlignment.Left;
            ib.VerticalAlignment = VerticalAlignment.Top;
            TextBlock gi = new TextBlock();
            gi.Text = glyph;
            gi.FontFamily = Ui.IconFont;
            gi.FontSize = 15;
            gi.Foreground = glyphFg;
            gi.HorizontalAlignment = HorizontalAlignment.Center;
            gi.VerticalAlignment = VerticalAlignment.Center;
            ib.Child = gi;
            g.Children.Add(ib);
            StackPanel t = new StackPanel();
            t.Margin = new Thickness(4, 0, 0, 0);
            t.Children.Add(Ui.Text(title, 12.8, Ui.TextMain, true));
            TextBlock d = Ui.Text(desc, 11.2, Ui.TextMuted, false);
            d.TextWrapping = TextWrapping.Wrap;
            d.LineHeight = 15.5;
            d.Margin = new Thickness(0, 4, 0, 0);
            t.Children.Add(d);
            Grid.SetColumn(t, 1);
            g.Children.Add(t);
            card.Child = g;
            return card;
        }

        void ToggleTerms()
        {
            _termsAccepted = !_termsAccepted;
            _termsBox.Background = _termsAccepted ? Ui.Blurple : Brushes.Transparent;
            _termsBox.BorderBrush = _termsAccepted ? Ui.Blurple : Ui.BorderStrong;
            _termsCheck.Visibility = _termsAccepted ? Visibility.Visible : Visibility.Collapsed;
            _installBtn.IsEnabled = _termsAccepted;
        }

        void ShowTerms()
        {
            Window dlg = new Window();
            dlg.Owner = this;
            dlg.Title = "Terms & notices";
            dlg.Width = 720;
            dlg.Height = 600;
            dlg.WindowStyle = WindowStyle.None;
            dlg.AllowsTransparency = true;
            dlg.Background = Brushes.Transparent;
            dlg.ResizeMode = ResizeMode.NoResize;
            dlg.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            dlg.ShowInTaskbar = false;
            try { dlg.Icon = Ui.LogoBitmap(Freedom); } catch { }

            Border shell = new Border();
            shell.Margin = new Thickness(18);
            shell.CornerRadius = new CornerRadius(16);
            LinearGradientBrush bg = new LinearGradientBrush();
            bg.StartPoint = new Point(0, 0);
            bg.EndPoint = new Point(1, 1);
            bg.GradientStops.Add(new GradientStop(Ui.Solid("#0B0E17").Color, 0));
            bg.GradientStops.Add(new GradientStop(Ui.Solid("#131829").Color, 1));
            shell.Background = bg;
            shell.BorderBrush = Ui.Solid("#2AFFFFFF");
            shell.BorderThickness = new Thickness(1);
            DropShadowEffect fx = new DropShadowEffect();
            fx.BlurRadius = 30;
            fx.ShadowDepth = 0;
            fx.Opacity = 0.6;
            fx.Color = Colors.Black;
            shell.Effect = fx;

            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(46) });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(54) });
            shell.Child = root;

            Grid top = new Grid();
            top.Margin = new Thickness(24, 0, 14, 0);
            top.MouseLeftButtonDown += delegate (object s, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed) { try { dlg.DragMove(); } catch { } }
            };
            TextBlock heading = Ui.Text("Terms & notices", 14, Ui.TextMain, true);
            heading.VerticalAlignment = VerticalAlignment.Center;
            top.Children.Add(heading);
            Border close = TitleButton("✕", true, delegate { dlg.Close(); });
            close.HorizontalAlignment = HorizontalAlignment.Right;
            close.VerticalAlignment = VerticalAlignment.Center;
            top.Children.Add(close);
            Grid.SetRow(top, 0);
            root.Children.Add(top);

            Border doc = new Border();
            doc.CornerRadius = new CornerRadius(10);
            doc.Background = Ui.Inset;
            doc.BorderBrush = Ui.CardBorder;
            doc.BorderThickness = new Thickness(1);
            doc.Margin = new Thickness(22, 2, 22, 2);
            ScrollViewer sv = new ScrollViewer();
            sv.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            sv.Padding = new Thickness(16, 12, 10, 12);
            TextBlock body = Ui.Text(InstallerCore.ReadTextResource("notice.txt"), 12, Ui.TextSecondary, false);
            body.TextWrapping = TextWrapping.Wrap;
            body.LineHeight = 19;
            body.FontFamily = new FontFamily("Consolas");
            body.FontSize = 11.3;
            sv.Content = body;
            doc.Child = sv;
            Grid.SetRow(doc, 1);
            root.Children.Add(doc);

            StackPanel foot = new StackPanel();
            foot.Orientation = Orientation.Horizontal;
            foot.HorizontalAlignment = HorizontalAlignment.Right;
            foot.VerticalAlignment = VerticalAlignment.Center;
            foot.Margin = new Thickness(0, 0, 22, 12);
            Button ok = Ui.MakeButton("Close", Ui.Blurple, Ui.BlurpleHover, Brushes.White, Brushes.Transparent, 9, 12.5, new Thickness(20, 9, 20, 9), true, 0);
            ok.Click += delegate { dlg.Close(); };
            foot.Children.Add(ok);
            Grid.SetRow(foot, 2);
            root.Children.Add(foot);

            dlg.Content = shell;
            dlg.ShowDialog();
        }

        // ---------------------------------------------------------------- Plugins

        Grid BuildPlugins()
        {
            int total = Catalog.Items.Count;
            int unavail = 0, vencordAvail = 0, extras = 0;
            foreach (CatalogPlugin p in Catalog.Items)
            {
                if (p.Kind == "unavailable") unavail++;
                else if (p.IsExtra) extras++;
                else vencordAvail++;
            }
            int vencordTotal = vencordAvail + unavail;
            int ready = vencordAvail + extras;

            Grid page = new Grid();
            page.Margin = new Thickness(42, 6, 42, 18);
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            page.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Grid header = new Grid();
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel hl = new StackPanel();
            hl.Children.Add(Ui.Text("Choose plugins", 26, Ui.TextMain, true));
            TextBlock hsub = Ui.Text("The full list from Vencord's official plugin feed on vencord.dev. Pick what runs on Phoenix.", 12, Ui.TextMuted, false);
            hsub.Margin = new Thickness(2, 4, 0, 0);
            hl.Children.Add(hsub);
            Grid.SetColumn(hl, 0);
            header.Children.Add(hl);

            Border badge;
            if (_vencord.Found)
            {
                badge = Ui.Pill("Vencord settings found · " + _vencord.MatchedCount + " supported · will be imported", Ui.GreenText, Ui.GreenSoft);
                badge.BorderBrush = Ui.Solid("#31FFFFFF");
                badge.BorderThickness = new Thickness(1);
                badge.ToolTip = _vencord.Path;
            }
            else
            {
                badge = Ui.Pill("No Vencord settings found · pick any plugins below", Ui.TextMuted, Ui.Solid("#1A2030"));
            }
            badge.VerticalAlignment = VerticalAlignment.Center;
            badge.HorizontalAlignment = HorizontalAlignment.Right;
            Grid.SetColumn(badge, 1);
            header.Children.Add(badge);
            Grid.SetRow(header, 0);
            page.Children.Add(header);

            Border statsBox = new Border();
            statsBox.CornerRadius = new CornerRadius(12);
            statsBox.Background = Ui.Card;
            statsBox.BorderBrush = Ui.CardBorder;
            statsBox.BorderThickness = new Thickness(1);
            statsBox.Padding = new Thickness(20, 10, 20, 10);
            statsBox.Margin = new Thickness(0, 12, 0, 0);
            Grid sg = new Grid();
            for (int i = 0; i < 4; i++) sg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            StackPanel st1 = StatBlock("VENCORD PLUGINS", vencordTotal.ToString());
            StackPanel st2 = StatBlock("WORK ON PHOENIX", vencordAvail.ToString());
            StackPanel st3 = StatBlock("PHOENIX EXTRAS", extras.ToString());
            TextBlock selVal;
            StackPanel st4 = StatBlock("SELECTED", "0", out selVal);
            _selectedValue = selVal;
            Grid.SetColumn(st1, 0);
            Grid.SetColumn(st2, 1);
            Grid.SetColumn(st3, 2);
            Grid.SetColumn(st4, 3);
            sg.Children.Add(st1);
            sg.Children.Add(st2);
            sg.Children.Add(st3);
            sg.Children.Add(st4);
            statsBox.Child = sg;
            Grid.SetRow(statsBox, 1);
            page.Children.Add(statsBox);

            Grid bar = new Grid();
            bar.Margin = new Thickness(0, 12, 0, 0);
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Border searchBox = new Border();
            searchBox.Width = 255;
            searchBox.Height = 36;
            searchBox.CornerRadius = new CornerRadius(9);
            searchBox.Background = Ui.Inset;
            searchBox.BorderBrush = Ui.CardBorder;
            searchBox.BorderThickness = new Thickness(1);
            Grid inner = new Grid();
            inner.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(32) });
            inner.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            TextBlock si = new TextBlock();
            si.Text = "\uE721";
            si.FontFamily = Ui.IconFont;
            si.FontSize = 12;
            si.Foreground = Ui.TextDim;
            si.HorizontalAlignment = HorizontalAlignment.Center;
            si.VerticalAlignment = VerticalAlignment.Center;
            inner.Children.Add(si);
            _search = new TextBox();
            _search.Background = Brushes.Transparent;
            _search.BorderThickness = new Thickness(0);
            _search.Foreground = Ui.TextMain;
            _search.CaretBrush = Brushes.White;
            _search.FontSize = 12.3;
            _search.FontFamily = Ui.Font;
            _search.VerticalContentAlignment = VerticalAlignment.Center;
            _search.Margin = new Thickness(0, 0, 8, 0);
            _search.FocusVisualStyle = null;
            Grid.SetColumn(_search, 1);
            inner.Children.Add(_search);
            _searchPlaceholder = Ui.Text("Search plugins", 12.3, Ui.TextDim, false);
            _searchPlaceholder.VerticalAlignment = VerticalAlignment.Center;
            _searchPlaceholder.Margin = new Thickness(3, 0, 0, 0);
            _searchPlaceholder.IsHitTestVisible = false;
            Grid.SetColumn(_searchPlaceholder, 1);
            inner.Children.Add(_searchPlaceholder);
            searchBox.Child = inner;
            Grid.SetColumn(searchBox, 0);
            bar.Children.Add(searchBox);

            StackPanel filters = new StackPanel();
            filters.Orientation = Orientation.Horizontal;
            filters.VerticalAlignment = VerticalAlignment.Center;
            filters.Margin = new Thickness(10, 0, 0, 0);
            AddFilter(filters, "all", "All " + total);
            AddFilter(filters, "available", "Available " + ready);
            AddFilter(filters, "unavailable", "Not on Phoenix " + unavail);
            AddFilter(filters, "extra", "Extras " + extras);
            Grid.SetColumn(filters, 1);
            bar.Children.Add(filters);

            StackPanel links = new StackPanel();
            links.Orientation = Orientation.Horizontal;
            links.VerticalAlignment = VerticalAlignment.Center;
            Button enableAll = Ui.MakeButton("Enable all", Brushes.Transparent, Ui.HoverSoft, Ui.TextMuted, Brushes.Transparent, 7, 11.5, new Thickness(8, 6, 8, 6), true, 0);
            enableAll.Click += delegate { SetAll(true); };
            Button disableAll = Ui.MakeButton("Disable all", Brushes.Transparent, Ui.HoverSoft, Ui.TextMuted, Brushes.Transparent, 7, 11.5, new Thickness(8, 6, 8, 6), true, 0);
            disableAll.Click += delegate { SetAll(false); };
            links.Children.Add(enableAll);
            links.Children.Add(disableAll);
            Grid.SetColumn(links, 2);
            bar.Children.Add(links);
            Grid.SetRow(bar, 2);
            page.Children.Add(bar);

            Border listBox = new Border();
            listBox.CornerRadius = new CornerRadius(12);
            listBox.Background = Ui.ListBg;
            listBox.BorderBrush = Ui.CardBorder;
            listBox.BorderThickness = new Thickness(1);
            listBox.Margin = new Thickness(0, 10, 0, 0);
            listBox.ClipToBounds = true;
            Grid listWrap = new Grid();
            ScrollViewer sv = new ScrollViewer();
            sv.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            sv.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            sv.Focusable = false;
            StackPanel rowsPanel = new StackPanel();
            sv.Content = rowsPanel;
            listWrap.Children.Add(sv);
            _emptyLabel = Ui.Text("No plugins match your search.", 12.5, Ui.TextMuted, false);
            _emptyLabel.HorizontalAlignment = HorizontalAlignment.Center;
            _emptyLabel.VerticalAlignment = VerticalAlignment.Center;
            _emptyLabel.Visibility = Visibility.Collapsed;
            _emptyLabel.IsHitTestVisible = false;
            listWrap.Children.Add(_emptyLabel);
            listBox.Child = listWrap;
            Grid.SetRow(listBox, 3);
            page.Children.Add(listBox);

            foreach (CatalogPlugin p in Catalog.Items)
            {
                PluginRowUi row = BuildRow(p);
                _rows.Add(row);
                rowsPanel.Children.Add(row.Root);
                ApplyRowToggle(row);
            }
            _search.TextChanged += delegate
            {
                _searchPlaceholder.Visibility = _search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
                ApplyFilter();
            };

            Grid foot = new Grid();
            foot.Margin = new Thickness(0, 12, 0, 0);
            Button back = Ui.MakeButton("← Back", Brushes.Transparent, Ui.HoverSoft, Ui.TextMuted, Ui.Solid("#22FFFFFF"), 9, 12.5, new Thickness(14, 9, 14, 9), false, 1);
            back.HorizontalAlignment = HorizontalAlignment.Left;
            back.VerticalAlignment = VerticalAlignment.Center;
            back.Click += delegate { ShowPage(0); };
            foot.Children.Add(back);
            StackPanel fr = new StackPanel();
            fr.Orientation = Orientation.Horizontal;
            fr.HorizontalAlignment = HorizontalAlignment.Right;
            fr.VerticalAlignment = VerticalAlignment.Center;
            _selectedFooter = Ui.Text("", 12, Ui.TextMuted, false);
            _selectedFooter.VerticalAlignment = VerticalAlignment.Center;
            _selectedFooter.Margin = new Thickness(0, 0, 14, 0);
            fr.Children.Add(_selectedFooter);
            Button next = Ui.MakeButton("Install " + (Freedom ? "FreedomPheonix" : "Discord") + "  →", Ui.Blurple, Ui.BlurpleHover, Brushes.White, Brushes.Transparent, 10, 13, new Thickness(22, 10, 20, 10), true, 0);
            _pluginsInstallBtn = next;
            next.Click += delegate { StartInstall(); };
            fr.Children.Add(next);
            foot.Children.Add(fr);
            Grid.SetRow(foot, 4);
            page.Children.Add(foot);

            UpdateFilterPills();
            UpdateSelection();
            ApplyFilter();
            return page;
        }

        StackPanel StatBlock(string label, string value)
        {
            TextBlock dummy;
            return StatBlock(label, value, out dummy);
        }

        StackPanel StatBlock(string label, string value, out TextBlock valueText)
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(Ui.Text(label, 10, Ui.TextDim, true));
            TextBlock v = Ui.Text(value, 19, Ui.TextMain, true);
            v.Margin = new Thickness(0, 1, 0, 0);
            sp.Children.Add(v);
            valueText = v;
            return sp;
        }

        void AddFilter(StackPanel host, string key, string text)
        {
            Border pill = new Border();
            pill.CornerRadius = new CornerRadius(15);
            pill.Padding = new Thickness(11, 5, 11, 6);
            pill.Margin = new Thickness(0, 0, 6, 0);
            pill.Cursor = Cursors.Hand;
            TextBlock t = Ui.Text(text, 11.3, Ui.TextMuted, true);
            pill.Child = t;
            pill.MouseLeftButtonUp += delegate { _filter = key; UpdateFilterPills(); ApplyFilter(); };
            host.Children.Add(pill);
            _filterPills.Add(pill);
            _filterTexts[key] = t;
            _filterByKey[key] = pill;
        }

        void UpdateFilterPills()
        {
            foreach (KeyValuePair<string, Border> kv in _filterByKey)
            {
                bool active = kv.Key == _filter;
                kv.Value.Background = active ? Ui.PillActiveBg : Ui.PillIdleBg;
                _filterTexts[kv.Key].Foreground = active ? Ui.PillActiveFg : Ui.TextMuted;
            }
        }

        PluginRowUi BuildRow(CatalogPlugin p)
        {
            PluginRowUi row = new PluginRowUi();
            row.Plugin = p;
            row.Root = new Border();
            row.Root.Height = 56;
            row.Root.Background = Brushes.Transparent;
            row.Root.BorderBrush = Ui.RowLine;
            row.Root.BorderThickness = new Thickness(0, 0, 0, 1);
            row.Root.Cursor = p.Available ? Cursors.Hand : Cursors.Arrow;
            string tip = p.Name + "\n" + p.Description;
            if (!string.IsNullOrEmpty(p.Authors)) tip += "\nby " + p.Authors;
            ToolTip tipObj = new ToolTip();
            tipObj.Content = tip;
            tipObj.Background = Ui.Solid("#1C2336");
            tipObj.Foreground = Ui.TextMain;
            tipObj.BorderBrush = Ui.Solid("#33FFFFFF");
            tipObj.BorderThickness = new Thickness(1);
            tipObj.Padding = new Thickness(9, 6, 9, 7);
            tipObj.FontFamily = Ui.Font;
            tipObj.FontSize = 11.5;
            row.Root.ToolTip = tipObj;

            Grid g = new Grid();
            g.Margin = new Thickness(14, 0, 14, 0);
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(42) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            if (p.Available)
            {
                row.Track = new Border();
                row.Track.Width = 38;
                row.Track.Height = 22;
                row.Track.CornerRadius = new CornerRadius(11);
                row.Track.HorizontalAlignment = HorizontalAlignment.Left;
                row.Track.VerticalAlignment = VerticalAlignment.Center;
                row.Thumb = new Ellipse();
                row.Thumb.Width = 16;
                row.Thumb.Height = 16;
                row.Thumb.Fill = Brushes.White;
                row.Thumb.Margin = new Thickness(3);
                row.Track.Child = row.Thumb;
                Grid.SetColumn(row.Track, 0);
                g.Children.Add(row.Track);
            }
            else
            {
                TextBlock dash = Ui.Text("–", 14, Ui.TextDim, true);
                dash.HorizontalAlignment = HorizontalAlignment.Center;
                dash.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(dash, 0);
                g.Children.Add(dash);
            }

            StackPanel txt = new StackPanel();
            txt.VerticalAlignment = VerticalAlignment.Center;
            TextBlock name = Ui.Text(p.Name, 13, p.Available ? Ui.TextMain : Ui.Solid("#7C8496"), true);
            txt.Children.Add(name);
            string desc = p.Description;
            if (!string.IsNullOrEmpty(p.Authors)) desc += "  ·  by " + p.Authors;
            TextBlock d = Ui.Text(desc, 11.3, p.Available ? Ui.TextMuted : Ui.Solid("#5B6478"), false);
            d.TextTrimming = TextTrimming.CharacterEllipsis;
            d.Margin = new Thickness(0, 2, 0, 0);
            txt.Children.Add(d);
            Grid.SetColumn(txt, 1);
            g.Children.Add(txt);

            Border badge;
            if (p.Kind == "vencord") badge = Ui.Pill("Vencord", Ui.BadgeBlueFg, Ui.BadgeBlueBg);
            else if (p.Kind == "extra") badge = Ui.Pill("Phoenix extra", Ui.BadgeExtraFg, Ui.BadgeExtraBg);
            else badge = Ui.Pill("Not on Phoenix", Ui.BadgeRedFg, Ui.BadgeRedBg);
            badge.HorizontalAlignment = HorizontalAlignment.Right;
            Grid.SetColumn(badge, 2);
            g.Children.Add(badge);
            row.Root.Child = g;

            row.Root.MouseEnter += delegate { if (p.Available) row.Root.Background = Ui.Solid("#08FFFFFF"); };
            row.Root.MouseLeave += delegate { row.Root.Background = Brushes.Transparent; };
            if (p.Available)
            {
                row.Root.MouseLeftButtonUp += delegate
                {
                    p.Enabled = !p.Enabled;
                    ApplyRowToggle(row);
                    UpdateSelection();
                };
            }
            return row;
        }

        void ApplyRowToggle(PluginRowUi row)
        {
            if (!row.Plugin.Available || row.Track == null) return;
            row.Track.Background = row.Plugin.Enabled ? Ui.Blurple : Ui.TrackOff;
            row.Thumb.HorizontalAlignment = row.Plugin.Enabled ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        }

        void SetAll(bool on)
        {
            foreach (PluginRowUi row in _rows)
            {
                if (!row.Plugin.Available) continue;
                row.Plugin.Enabled = on;
                ApplyRowToggle(row);
            }
            UpdateSelection();
        }

        void UpdateSelection()
        {
            int n = 0;
            foreach (PluginRowUi row in _rows)
            {
                if (row.Plugin.Available && row.Plugin.Enabled) n++;
            }
            if (_selectedValue != null) _selectedValue.Text = n.ToString();
            if (_selectedFooter != null) _selectedFooter.Text = n + " of " + CountAvailable() + " plugins selected";
        }

        int CountAvailable()
        {
            int n = 0;
            foreach (PluginRowUi row in _rows) if (row.Plugin.Available) n++;
            return n;
        }

        void ApplyFilter()
        {
            if (_search == null) return;
            string q = _search.Text.Trim().ToLowerInvariant();
            int visible = 0;
            foreach (PluginRowUi row in _rows)
            {
                CatalogPlugin p = row.Plugin;
                bool okFilter = _filter == "all"
                    || (_filter == "available" && p.Available)
                    || (_filter == "unavailable" && !p.Available)
                    || (_filter == "extra" && p.IsExtra);
                bool okText = q.Length == 0
                    || p.Name.ToLowerInvariant().Contains(q)
                    || p.Description.ToLowerInvariant().Contains(q)
                    || p.Authors.ToLowerInvariant().Contains(q)
                    || p.Tags.ToLowerInvariant().Contains(q);
                bool show = okFilter && okText;
                row.Root.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
                if (show) visible++;
            }
            if (_emptyLabel != null) _emptyLabel.Visibility = visible == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        // ---------------------------------------------------------------- Progress

        Grid BuildProgress()
        {
            Grid page = new Grid();
            page.Margin = new Thickness(48, 20, 48, 22);
            StackPanel sp = new StackPanel();
            page.Children.Add(sp);

            TextBlock over = Ui.Text("INSTALLING", 11, Ui.BlurpleHi, true);
            sp.Children.Add(over);
            TextBlock heading = Ui.Text("Setting up Discord", 28, Ui.TextMain, true);
            heading.Margin = new Thickness(0, 4, 0, 0);
            sp.Children.Add(heading);
            _statusText = Ui.Text("Preparing...", 12.5, Ui.TextMuted, false);
            _statusText.Margin = new Thickness(0, 6, 0, 0);
            sp.Children.Add(_statusText);

            Grid barRow = new Grid();
            barRow.Margin = new Thickness(0, 20, 0, 0);
            barRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            barRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _progressTrack = new Border();
            _progressTrack.Height = 8;
            _progressTrack.CornerRadius = new CornerRadius(4);
            _progressTrack.Background = Ui.Solid("#1D2332");
            _progressTrack.ClipToBounds = true;
            _progressTrack.VerticalAlignment = VerticalAlignment.Center;
            _progressFill = new Border();
            _progressFill.Height = 8;
            _progressFill.Width = 0;
            _progressFill.CornerRadius = new CornerRadius(4);
            _progressFill.HorizontalAlignment = HorizontalAlignment.Left;
            LinearGradientBrush grad = new LinearGradientBrush();
            grad.StartPoint = new Point(0, 0);
            grad.EndPoint = new Point(1, 0);
            grad.GradientStops.Add(new GradientStop(Ui.Blurple.Color, 0));
            grad.GradientStops.Add(new GradientStop(Ui.BlurpleHi.Color, 1));
            _progressFill.Background = grad;
            _progressTrack.Child = _progressFill;
            _progressTrack.SizeChanged += delegate { UpdateProgressVisual(); };
            Grid.SetColumn(_progressTrack, 0);
            barRow.Children.Add(_progressTrack);
            _progressPct = Ui.Text("0%", 13, Ui.TextMain, true);
            _progressPct.VerticalAlignment = VerticalAlignment.Center;
            _progressPct.Margin = new Thickness(12, 0, 0, 0);
            _progressPct.MinWidth = 42;
            _progressPct.TextAlignment = TextAlignment.Right;
            Grid.SetColumn(_progressPct, 1);
            barRow.Children.Add(_progressPct);
            sp.Children.Add(barRow);

            Border card = new Border();
            card.CornerRadius = new CornerRadius(12);
            card.Background = Ui.Card;
            card.BorderBrush = Ui.CardBorder;
            card.BorderThickness = new Thickness(1);
            card.Padding = new Thickness(18, 8, 18, 8);
            card.Margin = new Thickness(0, 20, 0, 0);
            StackPanel steps = new StackPanel();
            string[] labels = new string[]
            {
                "Extract Discord and engine files",
                "Prepare plugins and settings",
                "Apply your plugin choices",
                "Set up secure connections",
                "Bring over earlier Discord data",
                "Create shortcuts and finish"
            };
            for (int i = 0; i < labels.Length; i++)
            {
                Grid row = new Grid();
                row.Height = 37;
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(30) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                Border dot = new Border();
                dot.Width = 22;
                dot.Height = 22;
                dot.CornerRadius = new CornerRadius(11);
                dot.Background = Ui.DotIdle;
                dot.HorizontalAlignment = HorizontalAlignment.Left;
                dot.VerticalAlignment = VerticalAlignment.Center;
                TextBlock check = Ui.Text("✓", 10, Brushes.White, false, true);
                check.HorizontalAlignment = HorizontalAlignment.Center;
                check.VerticalAlignment = VerticalAlignment.Center;
                check.Visibility = Visibility.Collapsed;
                dot.Child = check;
                Grid.SetColumn(dot, 0);
                row.Children.Add(dot);
                TextBlock lab = Ui.Text(labels[i], 12.8, Ui.TextDim, false);
                lab.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(lab, 1);
                row.Children.Add(lab);
                TextBlock det = Ui.Text("", 11.2, Ui.TextDim, false);
                det.VerticalAlignment = VerticalAlignment.Center;
                det.Margin = new Thickness(10, 0, 0, 0);
                Grid.SetColumn(det, 2);
                row.Children.Add(det);
                steps.Children.Add(row);
                _stepDots[i] = dot;
                _stepChecks[i] = check;
                _stepLabels[i] = lab;
                _stepDetails[i] = det;
            }
            card.Child = steps;
            sp.Children.Add(card);

            TextBlock note = Ui.Text("Everything stays on this PC. This usually takes about a minute.", 11.5, Ui.TextDim, false);
            note.Margin = new Thickness(0, 14, 0, 0);
            sp.Children.Add(note);
            return page;
        }

        void ResetProgressUi()
        {
            for (int i = 0; i < 6; i++)
            {
                _stepDots[i].Background = Ui.DotIdle;
                _stepChecks[i].Visibility = Visibility.Collapsed;
                _stepLabels[i].Foreground = Ui.TextDim;
                _stepLabels[i].FontWeight = FontWeights.Normal;
                _stepDetails[i].Text = "";
            }
            _activeStep = -1;
            _shownPercent = 0;
            _targetPercent = 0;
            _progressFill.Width = 0;
            _progressPct.Text = "0%";
            _statusText.Text = "Preparing...";
            _statusText.Foreground = Ui.TextMuted;
        }

        void SetActiveStep(int step)
        {
            for (int i = 0; i < 6; i++)
            {
                bool done = i < step;
                bool active = i == step;
                _stepDots[i].Background = done ? Ui.Green : (active ? Ui.Blurple : Ui.DotIdle);
                _stepChecks[i].Visibility = done ? Visibility.Visible : Visibility.Collapsed;
                _stepLabels[i].Foreground = done ? Ui.TextMuted : (active ? Ui.TextMain : Ui.TextDim);
                _stepLabels[i].FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
            }
        }

        void ApplyProgress(InstallProgress p)
        {
            if (p.Percent > _targetPercent) _targetPercent = p.Percent;
            if (p.Step != _activeStep)
            {
                _activeStep = p.Step;
                SetActiveStep(p.Step);
            }
            if (!string.IsNullOrEmpty(p.Detail))
            {
                _statusText.Text = p.Detail;
                if (p.Step >= 0 && p.Step < 6) _stepDetails[p.Step].Text = p.Detail;
            }
        }

        void StartTimer()
        {
            if (_timer == null)
            {
                _timer = new DispatcherTimer();
                _timer.Interval = TimeSpan.FromMilliseconds(33);
                _timer.Tick += delegate { OnTick(); };
            }
            _timer.Start();
        }

        void StopTimer()
        {
            if (_timer != null) _timer.Stop();
        }

        void OnTick()
        {
            if (_installing && _activeStep == 0 && _targetPercent < 52) _targetPercent += 0.25;
            if (_targetPercent > 100) _targetPercent = 100;
            double diff = _targetPercent - _shownPercent;
            if (diff > 0)
            {
                _shownPercent += Math.Max(0.07, diff * 0.10);
                if (_shownPercent > _targetPercent) _shownPercent = _targetPercent;
            }
            UpdateProgressVisual();
        }

        void UpdateProgressVisual()
        {
            if (_progressTrack == null) return;
            double w = _progressTrack.ActualWidth;
            _progressFill.Width = Math.Max(0, Math.Min(w, w * _shownPercent / 100.0));
            _progressPct.Text = ((int)Math.Floor(_shownPercent)).ToString() + "%";
        }

        void StartInstall()
        {
            if (_busy) return;
            _busy = true;
            _installing = true;
            ResetProgressUi();
            ShowPage(2);

            HashSet<string> selected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (PluginRowUi row in _rows)
            {
                if (row.Plugin.Available && row.Plugin.Enabled && !string.IsNullOrEmpty(row.Plugin.EngineId))
                    selected.Add(row.Plugin.EngineId);
            }
            // no_track is not a row in the picker: keep it only if an earlier config had it on.
            HashSet<string> prev = InstallerCore.ReadPreviousSelection(_opts.Dir);
            if (prev != null && prev.Contains("no_track")) selected.Add("no_track");

            Options optCopy = new Options();
            optCopy.Dir = _opts.Dir;
            optCopy.NoShortcuts = _opts.NoShortcuts;
            optCopy.Silent = false;
            optCopy.Style = _style;

            Thread t = new Thread(delegate ()
            {
                try
                {
                    InstallResult res = InstallerCore.Run(optCopy, selected, delegate (InstallProgress p)
                    {
                        Dispatcher.BeginInvoke(new Action(delegate () { ApplyProgress(p); }));
                    });
                    Dispatcher.BeginInvoke(new Action(delegate () { FinishInstalled(res); }));
                }
                catch (Exception ex)
                {
                    InstallerCore.LogError(ex);
                    Dispatcher.BeginInvoke(new Action(delegate () { Failed(ex); }));
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        void FinishInstalled(InstallResult res)
        {
            _installing = false;
            _targetPercent = 100;
            _shownPercent = 100;
            UpdateProgressVisual();
            _activeStep = 6;
            SetActiveStep(6);
            _result = res;
            PopulateDone(res);
            _busy = false;
            ShowPage(3);
        }

        void Failed(Exception ex)
        {
            _installing = false;
            StopTimer();
            _busy = false;
            _statusText.Text = "Installation failed: " + ex.Message;
            _statusText.Foreground = Ui.Red;
            MessageBox.Show(this,
                "Discord could not be installed.\n\n" + ex.Message +
                "\n\nDetails were written to:\n" + Path.Combine(Path.GetTempPath(), "DiscordSetup.log"),
                "Discord Setup", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        // ---------------------------------------------------------------- Done

        Grid BuildDone()
        {
            Grid page = new Grid();
            page.Margin = new Thickness(46, 6, 46, 22);
            StackPanel sp = new StackPanel();
            sp.VerticalAlignment = VerticalAlignment.Center;
            sp.HorizontalAlignment = HorizontalAlignment.Center;
            page.Children.Add(sp);

            Border circle = new Border();
            circle.Width = 84;
            circle.Height = 84;
            circle.CornerRadius = new CornerRadius(42);
            circle.Background = Ui.GreenSoft;
            circle.BorderBrush = Ui.GreenBorder;
            circle.BorderThickness = new Thickness(1.5);
            TextBlock ck = Ui.Text("✓", 34, Ui.Solid("#4ADE80"), false, true);
            ck.HorizontalAlignment = HorizontalAlignment.Center;
            ck.VerticalAlignment = VerticalAlignment.Center;
            circle.Child = ck;
            sp.Children.Add(circle);

            TextBlock h = Ui.Text(Freedom ? "FreedomPheonix is ready" : "Discord is ready", 32, Ui.TextMain, true);
            _doneTitle = h;
            h.HorizontalAlignment = HorizontalAlignment.Center;
            h.Margin = new Thickness(0, 16, 0, 0);
            sp.Children.Add(h);
            TextBlock sub = Ui.Text("Phoenix and your plugins are installed.", 13, Ui.TextMuted, false);
            sub.HorizontalAlignment = HorizontalAlignment.Center;
            sub.Margin = new Thickness(0, 6, 0, 0);
            sp.Children.Add(sub);

            sp.Children.Add(CreditLine(6));

            _doneSummary = new StackPanel();
            _doneSummary.Width = 560;
            _doneSummary.Margin = new Thickness(0, 20, 0, 0);
            sp.Children.Add(_doneSummary);

            StackPanel buttons = new StackPanel();
            buttons.Orientation = Orientation.Horizontal;
            buttons.HorizontalAlignment = HorizontalAlignment.Center;
            buttons.Margin = new Thickness(0, 22, 0, 0);
            Button open = Ui.MakeButton("Open Discord", Ui.Blurple, Ui.BlurpleHover, Brushes.White, Brushes.Transparent, 10, 13, new Thickness(26, 11, 26, 11), true, 0);
            open.Click += delegate
            {
                try
                {
                    InstallerCore.OpenApp(_result != null ? _result.Dir : _opts.Dir);
                    Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Could not open Discord:\n\n" + ex.Message, "Discord Setup", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            };
            buttons.Children.Add(open);
            Button close = Ui.MakeButton("Close", Brushes.Transparent, Ui.HoverSoft, Ui.TextMuted, Ui.Solid("#22FFFFFF"), 10, 13, new Thickness(22, 10, 22, 10), false, 1);
            close.Margin = new Thickness(10, 0, 0, 0);
            close.Click += delegate { Close(); };
            buttons.Children.Add(close);
            sp.Children.Add(buttons);
            return page;
        }

        void PopulateDone(InstallResult r)
        {
            _doneSummary.Children.Clear();
            Border card = new Border();
            card.CornerRadius = new CornerRadius(12);
            card.Background = Ui.Card;
            card.BorderBrush = Ui.CardBorder;
            card.BorderThickness = new Thickness(1);
            card.Padding = new Thickness(18, 8, 18, 8);
            StackPanel rows = new StackPanel();
            AddDoneRow(rows, "Plugins enabled", r.PluginsEnabled + " on Phoenix");
            if (r.VencordFound) AddDoneRow(rows, "Vencord settings", "Copied from " + r.VencordName + " (" + r.VencordMatched + " supported)");
            else AddDoneRow(rows, "Vencord settings", "No Vencord settings found");
            AddDoneRow(rows, "Installed to", r.Dir);
            AddDoneRow(rows, "Shortcuts", r.ShortcutsCreated ? "Desktop and Start Menu" : "Not created");
            card.Child = rows;
            _doneSummary.Children.Add(card);
        }

        void AddDoneRow(StackPanel host, string label, string value)
        {
            Grid g = new Grid();
            g.Height = 31;
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            TextBlock l = Ui.Text(label, 12.3, Ui.TextMuted, false);
            l.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(l);
            TextBlock v = Ui.Text(value, 11.8, Ui.TextMain, true);
            v.VerticalAlignment = VerticalAlignment.Center;
            v.HorizontalAlignment = HorizontalAlignment.Right;
            v.TextTrimming = TextTrimming.CharacterEllipsis;
            v.Margin = new Thickness(16, 0, 0, 0);
            v.ToolTip = value;
            Grid.SetColumn(v, 1);
            g.Children.Add(v);
            host.Children.Add(g);
        }

        void SetupPreview()
        {
            if (_opts.Preview == "welcome")
            {
                ShowPage(0);
                if (!_termsAccepted) ToggleTerms();
            }
            else if (_opts.Preview == "plugins")
            {
                ShowPage(1);
            }
            else if (_opts.Preview == "progress")
            {
                ShowPage(2);
                _installing = true;
                ApplyProgress(new InstallProgress { Step = 0, Percent = 54, Detail = "Discord files extracted" });
                ApplyProgress(new InstallProgress { Step = 1, Percent = 63, Detail = "Configuration ready" });
                ApplyProgress(new InstallProgress { Step = 2, Percent = 71, Detail = "Applying plugins: 42 / 136" });
                _installing = false;
                _targetPercent = 71;
                _shownPercent = 71;
                UpdateProgressVisual();
            }
            else if (_opts.Preview == "done")
            {
                InstallResult r = new InstallResult();
                r.Dir = Path.GetFullPath(_opts.Dir);
                r.PluginsEnabled = 137;
                r.PluginsAvailable = 141;
                r.PluginsSelected = 136;
                r.VencordFound = true;
                r.VencordName = "Vencord";
                r.VencordMatched = 33;
                r.ShortcutsCreated = true;
                _result = r;
                PopulateDone(r);
                ShowPage(3);
            }
            else ShowPage(0);
        }
    }
}
