using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
static class Program {
  public static Icon AppIcon;
  [STAThread] static void Main() {
    bool first;
    using (var mutex = new Mutex(true, "WindowsTiled.Single", out first)) {
      if (!first) return;
      N.SetProcessDpiAwarenessContext((IntPtr)(-4));
      Application.EnableVisualStyles();
      Config.Load();
      System.Runtime.GCSettings.LatencyMode = System.Runtime.GCLatencyMode.SustainedLowLatency;
      AppIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
      using (var manager = new Manager()) {
        AppDomain.CurrentDomain.UnhandledException += (s, e) => manager.Dispose();
        var menuView = new GlassMenu(); var canvas = new CanvasView();
        menuView.VisibleChanged += (s, e) => { if (!menuView.Visible) manager.Capture = null; };
        Wallpaper.Set(Config.Get("current", ""));
        var rotate = new System.Windows.Forms.Timer();
        Action schedule = () => { int m = Config.Int("minutes", 0); rotate.Stop(); if (m > 0) { rotate.Interval = m * 60000; rotate.Start(); } };
        rotate.Tick += (s, e) => Wallpaper.Next();
        manager.OpenLauncher = () => { if (Shell.Send("launcher")) return; if (menuView.Visible) menuView.Hide(); else Pages.Launcher(menuView); };
        manager.OpenCanvas = () => canvas.Toggle(manager.Windows());
        manager.OpenSettings = tab => { if (tab == 2 && Shell.Send("themes")) return; Pages.Settings(menuView, manager, schedule, tab); };
        var sync = new Control(); var ready = sync.Handle;
        Shell.Picked = path => sync.BeginInvoke((Action)(() => Wallpaper.Set(path)));
        Shell.Asked = manager.FromShell;
        Shell.Start();
        var menu = new ContextMenuStrip();
        menu.Items.Add("Settings", null, (s, e) => manager.OpenSettings(0));
        menu.Items.Add("Next wallpaper", null, (s, e) => Wallpaper.Next());
        menu.Items.Add("Exit", null, (s, e) => Application.Exit());
        using (var tray = new NotifyIcon { Icon = AppIcon, Text = "WindowsTiled", ContextMenuStrip = menu, Visible = true }) {
          tray.DoubleClick += (s, e) => manager.OpenSettings(0);
          schedule();
          var warm = new Thread(() => {
            foreach (var f in Wallpaper.Files()) Wallpaper.Thumb(f);
            foreach (var root in new[] { Environment.SpecialFolder.StartMenu, Environment.SpecialFolder.CommonStartMenu })
              try { foreach (var f in System.IO.Directory.GetFiles(Environment.GetFolderPath(root), "*.lnk", System.IO.SearchOption.AllDirectories)) Pages.AppIcon(f); } catch (Exception) { }
          }) { IsBackground = true };
          warm.SetApartmentState(ApartmentState.STA); warm.Start();
          Application.Run();
          VideoWall.Stop(); Shell.Stop();
        }
      }
    }
  }
}
