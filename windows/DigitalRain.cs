// Digital Rain screensaver host.
// Hosts the WebGL page (web/index.html, embedded) in WebView2, one borderless window per monitor.
// Single file: the WebView2 managed DLLs, WebView2Loader.dll and the page are embedded resources.
//
//   /s            run fullscreen on every monitor
//   /p <hwnd>     preview inside the Screen Saver Settings dialog
//   /c[:hwnd]     settings dialog (also the default with no arguments)
//   /w            windowed test mode (no exit on input)
//
// Compiled with the .NET Framework 4.x csc.exe (C# 5): no string interpolation, no ?. etc.

using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

[assembly: AssemblyTitle("Digital Rain")]
[assembly: AssemblyDescription("Digital Rain screensaver")]
[assembly: AssemblyProduct("Digital Rain")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace DigitalRain
{
    static class Program
    {
        [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr v);

        [STAThread]
        static void Main(string[] args)
        {
            try { SetProcessDpiAwarenessContext(new IntPtr(-4)); } catch { }   // per-monitor v2: crisp at any scaling
            AppDomain.CurrentDomain.AssemblyResolve += Resolve;
            try { Start(args); }
            catch (Exception ex)
            {
                try
                {
                    var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DigitalRain");
                    Directory.CreateDirectory(dir);
                    File.AppendAllText(Path.Combine(dir, "error.log"), DateTime.Now + " " + ex + Environment.NewLine);
                }
                catch { }
            }
        }

        // Separate, non-inlined method: Saver's WebView2-typed members must not be touched while
        // Main itself is JIT-compiled, i.e. before the embedded-assembly resolver is registered.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Start(string[] args) { Saver.Run(args); }

        internal static byte[] Res(string name)
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                if (s == null) return null;
                using (var m = new MemoryStream()) { s.CopyTo(m); return m.ToArray(); }
            }
        }

        static Assembly Resolve(object sender, ResolveEventArgs e)
        {
            var b = Res(new AssemblyName(e.Name).Name + ".dll");
            return b == null ? null : Assembly.Load(b);
        }
    }

    class Settings
    {
        public int Size = 22, Speed = 100, Bloom = 100, Density = 100, Fps = 0;
        const string Key = @"Software\DigitalRain";

        static int Get(RegistryKey k, string n, int d) { try { return Convert.ToInt32(k.GetValue(n, d)); } catch { return d; } }

        public static Settings Load()
        {
            var s = new Settings();
            using (var k = Registry.CurrentUser.OpenSubKey(Key))
            {
                if (k == null) return s;
                s.Size = Get(k, "Size", s.Size); s.Speed = Get(k, "Speed", s.Speed);
                s.Bloom = Get(k, "Bloom", s.Bloom); s.Density = Get(k, "Density", s.Density); s.Fps = Get(k, "Fps", s.Fps);
            }
            return s;
        }

        public void Save()
        {
            using (var k = Registry.CurrentUser.CreateSubKey(Key))
            {
                k.SetValue("Size", Size, RegistryValueKind.DWord); k.SetValue("Speed", Speed, RegistryValueKind.DWord);
                k.SetValue("Bloom", Bloom, RegistryValueKind.DWord); k.SetValue("Density", Density, RegistryValueKind.DWord);
                k.SetValue("Fps", Fps, RegistryValueKind.DWord);
            }
        }

        public string Query()
        {
            return string.Format(CultureInfo.InvariantCulture, "size={0}&speed={1:0.##}&bloom={2:0.##}&density={3:0.##}&fps={4}",
                Size, Speed / 100.0, Bloom / 100.0, Density / 100.0, Fps);
        }
    }

    static class Saver
    {
        [DllImport("user32.dll")] static extern IntPtr SetParent(IntPtr child, IntPtr parent);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
        const int GWL_STYLE = -16, WS_CHILD = 0x40000000;

        internal static readonly string Base = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DigitalRain");
        internal static string WebDir { get { return Path.Combine(Base, "web"); } }
        static Task<CoreWebView2Environment> envTask;

        internal static Task<CoreWebView2Environment> Env()
        {
            if (envTask == null)
            {
                var opts = new CoreWebView2EnvironmentOptions(
                    "--disable-features=OptimizationGuideOnDeviceModel,OptimizationGuideModelDownloading");
                envTask = CoreWebView2Environment.CreateAsync(null, Path.Combine(Base, "WebView2"), opts);
            }
            return envTask;
        }

        static void Extract(string res, string path)
        {
            var b = Program.Res(res);
            try
            {
                if (File.Exists(path) && File.ReadAllBytes(path).SequenceEqual(b)) return;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, b);
            }
            catch (IOException) { /* another instance holds it; the existing copy is fine */ }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void Run(string[] args)
        {
            string mode = "c"; IntPtr hwnd = IntPtr.Zero;
            if (args.Length > 0)
            {
                string a = args[0].Trim().TrimStart('/', '-').ToLowerInvariant(), val = null;
                int colon = a.IndexOf(':');
                if (colon >= 0) { val = a.Substring(colon + 1); a = a.Substring(0, colon); }
                else if (args.Length > 1) val = args[1];
                if (a.Length > 0) mode = a.Substring(0, 1);
                long h; if (val != null && long.TryParse(val, out h)) hwnd = new IntPtr(h);
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (mode == "c") { Application.Run(new ConfigForm()); return; }

            Extract("WebView2Loader.dll", Path.Combine(Base, "bin", "WebView2Loader.dll"));
            Extract("index.html", Path.Combine(WebDir, "index.html"));
            CoreWebView2Environment.SetLoaderDllFolderPath(Path.Combine(Base, "bin"));

            string q = Settings.Load().Query();

            if (mode == "p")
            {
                if (hwnd == IntPtr.Zero) return;
                var f = new RainForm(Rectangle.Empty, q + "&saver=1&preview=1", RainForm.Kind.Preview);
                var h = f.Handle;
                SetWindowLong(h, GWL_STYLE, GetWindowLong(h, GWL_STYLE) | WS_CHILD);
                SetParent(h, hwnd);
                RECT r; GetClientRect(hwnd, out r);
                f.Location = Point.Empty; f.Size = new Size(r.R - r.L, r.B - r.T);
                var t = new System.Windows.Forms.Timer { Interval = 500 };
                t.Tick += delegate { if (!IsWindow(hwnd)) Application.Exit(); };
                t.Start();
                f.Show();
                Application.Run();
                return;
            }

            if (mode == "w")
            {
                Application.Run(new RainForm(new Rectangle(100, 100, 1280, 760), q, RainForm.Kind.Window));
                return;
            }

            // "s": fullscreen on every monitor
            bool created;
            using (var mx = new Mutex(true, "DigitalRainScreensaver", out created))
            {
                if (!created) return;
                foreach (var scr in Screen.AllScreens)
                    new RainForm(scr.Bounds, q + "&saver=1", RainForm.Kind.Fullscreen).Show();
                Cursor.Hide();
                var start = Cursor.Position;
                var t = new System.Windows.Forms.Timer { Interval = 100 };
                int grace = 8;   // ignore the first ~0.8s (window creation can nudge the cursor)
                t.Tick += delegate
                {
                    var p = Cursor.Position;
                    if (grace > 0) { grace--; start = p; return; }
                    if (Math.Abs(p.X - start.X) + Math.Abs(p.Y - start.Y) > 12) Application.Exit();
                };
                t.Start();
                Application.Run();
            }
        }
    }

    class RainForm : Form
    {
        internal enum Kind { Fullscreen, Preview, Window }
        readonly WebView2 wv;
        readonly string query;
        readonly Kind kind;

        public RainForm(Rectangle bounds, string query, Kind kind)
        {
            this.query = query; this.kind = kind;
            Text = "Digital Rain";
            BackColor = Color.Black;
            StartPosition = FormStartPosition.Manual;
            if (kind == Kind.Window) { Bounds = bounds; FormBorderStyle = FormBorderStyle.Sizable; }
            else
            {
                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                if (kind == Kind.Fullscreen) { Bounds = bounds; TopMost = true; }
            }
            wv = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.Black };
            Controls.Add(wv);
            if (kind == Kind.Fullscreen)
            {
                KeyPreview = true;
                KeyDown += delegate { Application.Exit(); };
                MouseDown += delegate { Application.Exit(); };
            }
            Load += async delegate { await Init(); };
        }

        async Task Init()
        {
            try
            {
                await wv.EnsureCoreWebView2Async(await Saver.Env());
                var c = wv.CoreWebView2;
                c.Settings.AreDefaultContextMenusEnabled = false;
                c.Settings.AreDevToolsEnabled = false;
                c.Settings.IsStatusBarEnabled = false;
                c.Settings.IsZoomControlEnabled = false;
                c.Settings.AreBrowserAcceleratorKeysEnabled = false;
                c.Settings.IsBuiltInErrorPageEnabled = false;
                c.SetVirtualHostNameToFolderMapping("rain.local", Saver.WebDir, CoreWebView2HostResourceAccessKind.Allow);
                if (kind == Kind.Fullscreen) c.WebMessageReceived += delegate { Application.Exit(); };
                c.Navigate("https://rain.local/index.html?" + query);
                if (kind == Kind.Fullscreen) { Activate(); wv.Focus(); }
            }
            catch (Exception ex)
            {
                try { File.AppendAllText(Path.Combine(Saver.Base, "error.log"), DateTime.Now + " " + ex + Environment.NewLine); } catch { }
                if (kind == Kind.Window) MessageBox.Show("WebView2 failed to start:\n" + ex.Message, "Digital Rain");
            }
        }
    }

    class ConfigForm : Form
    {
        readonly Settings s = Settings.Load();
        TrackBar tSize, tSpeed, tBloom, tDensity; ComboBox cFps;

        TrackBar Row(TableLayoutPanel g, string label, int min, int max, int val, Func<int, string> fmt)
        {
            var l = new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 10, 8, 3) };
            var v = new Label { AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(6, 10, 3, 3), MinimumSize = new Size(52, 0) };
            var t = new TrackBar { Minimum = min, Maximum = max, Value = Math.Max(min, Math.Min(max, val)), TickStyle = TickStyle.None, Dock = DockStyle.Fill, AutoSize = false, Height = 32 };
            t.ValueChanged += delegate { v.Text = fmt(t.Value); };
            v.Text = fmt(t.Value);
            g.Controls.Add(l); g.Controls.Add(t); g.Controls.Add(v);
            return t;
        }

        public ConfigForm()
        {
            Text = "Digital Rain Settings";
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Dpi; AutoScaleDimensions = new SizeF(96, 96);
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(460, 300);

            var g = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 3, AutoSize = true, Padding = new Padding(12, 12, 12, 0) };
            g.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            g.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            g.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tSize = Row(g, "Glyph size", 10, 64, s.Size, x => x + " px");
            tSpeed = Row(g, "Rain speed", 20, 300, s.Speed, x => x + "%");
            tDensity = Row(g, "Density", 20, 300, s.Density, x => x + "%");
            tBloom = Row(g, "Glow", 0, 300, s.Bloom, x => x == 0 ? "off" : x + "%");
            g.Controls.Add(new Label { Text = "Frame rate", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 10, 8, 3) });
            cFps = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140, Margin = new Padding(3, 6, 3, 3) };
            cFps.Items.AddRange(new object[] { "Display refresh", "60 fps", "30 fps" });
            cFps.SelectedIndex = s.Fps == 60 ? 1 : s.Fps == 30 ? 2 : 0;
            g.Controls.Add(cFps);
            Controls.Add(g);

            var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, Height = 48, Padding = new Padding(8) };
            var ok = new Button { Text = "OK", Width = 84 };
            var cancel = new Button { Text = "Cancel", Width = 84, DialogResult = DialogResult.Cancel };
            var test = new Button { Text = "Test", Width = 84 };
            var defaults = new Button { Text = "Defaults", Width = 84 };
            ok.Click += delegate { Apply(); s.Save(); Close(); };
            test.Click += delegate { Apply(); s.Save(); Process.Start(Application.ExecutablePath, "/s"); };
            defaults.Click += delegate { tSize.Value = 22; tSpeed.Value = 100; tDensity.Value = 100; tBloom.Value = 100; cFps.SelectedIndex = 0; };
            bar.Controls.Add(cancel); bar.Controls.Add(ok); bar.Controls.Add(test); bar.Controls.Add(defaults);
            Controls.Add(bar);
            AcceptButton = ok; CancelButton = cancel;
        }

        void Apply()
        {
            s.Size = tSize.Value; s.Speed = tSpeed.Value; s.Density = tDensity.Value; s.Bloom = tBloom.Value;
            s.Fps = cFps.SelectedIndex == 1 ? 60 : cFps.SelectedIndex == 2 ? 30 : 0;
        }
    }
}
