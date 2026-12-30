using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;
class Item { public string Text; public Func<string> Value; public Action Go, Alt; public Action<int> Step; public Image Icon; public string Hint; public Func<bool> On; public Func<int> Num; public int Min, Max, By; public Color? Swatch; }
class GlassMenu : Form {
  readonly FrameClock anim; int baseY; Item slider;
  readonly Dictionary<string,float> knobs = new Dictionary<string,float>();
  List<Item> items = new List<Item>();
  Func<int, string, List<Item>> source; string[] tabs; bool grid;
  string query = ""; int tab, sel, top; float hx, hy, appear;
  public GlassMenu() {
    anim = new FrameClock(this);
    FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; DoubleBuffered = true; KeyPreview = true;
    StartPosition = FormStartPosition.Manual; BackColor = Color.Black;
    Deactivate += (s, e) => Hide();
    anim.Tick = () => {
      var c = Cell(sel);
      float k = Glass.Ease(.28f);
      appear += (1 - appear) * k; hx += (c.X - hx) * k; hy += (c.Y - hy) * k;
      Top = baseY + (int)((1 - appear) * 22);
      if (appear > .995f && Math.Abs(c.Y - hy) < .5f && Math.Abs(c.X - hx) < .5f) { appear = 1; Top = baseY; anim.Stop(); }
      Invalidate();
    };
  }
  public void Open(string[] names, int start, bool tiles, Func<int, string, List<Item>> src) {
    tabs = names; tab = start; grid = tiles; source = src; query = ""; sel = top = 0; appear = 0; slider = null;
    var a = Screen.FromPoint(Cursor.Position).WorkingArea;
    Size = new Size(Math.Min(names.Length > 1 ? 880 : 640, a.Width), Math.Min(600, a.Height));
    Location = new Point(a.X + (a.Width - Width) / 2, a.Y + (a.Height - Height) / 2);
    baseY = Top; Reload(); Show(); Activate(); N.SetForegroundWindow(Handle);
    Glass.Blur(this); Invalidate();
  }
  public void Reload() { items = source(tab, query); sel = Math.Max(0, Math.Min(sel, items.Count - 1)); Move(0); }
  bool Tiles { get { return grid || tabs[tab] == "Wallpapers"; } }
  int Side { get { return tabs.Length > 1 ? 200 : 0; } }
  int Cols { get { return Tiles ? 3 : 1; } }
  int RowH { get { return Tiles ? 140 : 62; } }
  Rectangle Cell(int i) { int w = (Width - Side - 40) / Cols; return new Rectangle(Side + 20 + i % Cols * w, 86 + (i / Cols - top) * RowH, w - 6, RowH - 6); }
  void Move(int by) {
    sel = Math.Max(0, Math.Min(items.Count - 1, sel + by));
    int visible = (Height - 96) / RowH, row = sel / Cols;
    if (row < top) top = row; if (row >= top + visible) top = row - visible + 1;
    anim.Start(); Invalidate();
  }
  void Do(Action a) { if (a != null) { a(); if (Visible) Reload(); } }
  Item Current { get { return items.Count > 0 ? items[sel] : null; } }
  void Tab(int t) { tab = t; sel = top = 0; query = ""; appear = .4f; Reload(); }
  protected override bool ProcessCmdKey(ref Message m, Keys k) {
    var it = Current;
    if (k == Keys.Escape) Hide();
    else if (k == Keys.Down) Move(Cols);
    else if (k == Keys.Up) Move(-Cols);
    else if (k == Keys.Left || k == Keys.Right) {
      int d = k == Keys.Left ? -1 : 1;
      if (Tiles) Move(d); else if (it != null && it.Step != null) Do(() => it.Step(d));
    }
    else if (k == Keys.Tab && tabs.Length > 1) Tab((tab + 1) % tabs.Length);
    else if (k == Keys.Enter) { if (it != null) Do(it.Go); else if (query.Length > 0) { Hide(); Manager.Start(query); } }
    else if (k == Keys.Delete) { if (it != null) Do(it.Alt); }
    else return base.ProcessCmdKey(ref m, k);
    return true;
  }
  protected override void OnKeyPress(KeyPressEventArgs e) {
    if (e.KeyChar == '\b') { if (query.Length > 0) query = query.Substring(0, query.Length - 1); }
    else if (!char.IsControl(e.KeyChar)) query += e.KeyChar; else return;
    sel = top = 0; Reload();
  }
  static readonly Dictionary<Image,Bitmap> scaled = new Dictionary<Image,Bitmap>();
  int Hit(Point p) { for (int i = 0; i < items.Count; i++) if (p.Y > 80 && Cell(i).Contains(p)) return i; return -1; }
  protected override void OnMouseMove(MouseEventArgs e) { if (slider != null) { Slide(e.X); return; }
    int i = Hit(e.Location); if (i >= 0 && i != sel) { sel = i; anim.Start(); } }
  Rectangle Track(Rectangle r) { return new Rectangle(r.Right - 230, r.Y + r.Height / 2 - 3, 160, 6); }
  void Slide(int x) {
    var t = Track(Cell(sel)); float f = Math.Max(0, Math.Min(1, (x - t.X) / (float)t.Width));
    int steps = (int)Math.Round((slider.Min + f * (slider.Max - slider.Min) - slider.Num()) / slider.By);
    if (steps != 0) { slider.Step(steps); Invalidate(); }
  }
  protected override void OnMouseDown(MouseEventArgs e) { int i = Hit(e.Location); if (i >= 0 && items[i].Num != null) { sel = i; slider = items[i]; Slide(e.X); } }
  protected override void OnMouseUp(MouseEventArgs e) { slider = null; }
  protected override void OnMouseClick(MouseEventArgs e) {
    if (e.X < Side) { int t = (e.Y - 70) / 42; if (e.Y >= 70 && t < tabs.Length) Tab(t); return; }
    int i = Hit(e.Location); if (i < 0) return;
    sel = i; var it = items[i];
    if (e.Button == MouseButtons.Right) Do(it.Alt);
    else if (it.Num != null) return;
    else if (it.Step != null) Do(() => it.Step(1));
    else Do(it.Go);
  }
  protected override void OnMouseWheel(MouseEventArgs e) { Move(e.Delta > 0 ? -Cols : Cols); }
  public static GraphicsPath Round(RectangleF r, float d) {
    var p = new GraphicsPath();
    p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
    p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p;
  }
  static void Pill(Graphics g, RectangleF r, Color c, float d) { using (var p = Round(r, d)) using (var b = new SolidBrush(c)) g.FillPath(b, p); }
  protected override void OnPaintBackground(PaintEventArgs e) { }
  protected override void OnPaint(PaintEventArgs e) {
    var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
    var accent = Wallpaper.Current; int alpha = Config.Int("glass", 65) * 255 / 100;
    g.Clear(Color.Transparent);
    Glass.Panel(g, new RectangleF(0, 0, Width - 1, Height - 1), Glass.Radius, Color.FromArgb(alpha, 16 + accent.R / 12, 18 + accent.G / 12, 30 + accent.B / 12), null);
    if (Side > 0) {
      Pill(g, new RectangleF(10, 10, Side - 10, Height - 20), Color.FromArgb(45, 0, 0, 0), 24);
      Glass.Text(g, "WindowsTiled", Glass.Title, Color.White, new RectangleF(26, 24, Side - 30, 30), StringAlignment.Near);
      for (int t = 0; t < tabs.Length; t++) {
        var r = new RectangleF(18, 70 + t * 42, Side - 28, 36);
        if (t == tab) Pill(g, r, Color.FromArgb(140, accent), 20);
        r.X += 14; r.Width -= 14; Glass.Text(g, tabs[t], Glass.Body, t == tab ? Color.White : Color.Silver, r, StringAlignment.Near);
      }
    }
    var search = new RectangleF(Side + 20, 22, Width - Side - 46, 44);
    Pill(g, search, Color.FromArgb(70, 0, 0, 0), 44);
    Glass.Text(g, query.Length > 0 ? query : "Type to search…", Glass.Body, query.Length > 0 ? Color.White : Color.Silver, new RectangleF(search.X + 18, search.Y, search.Width - 30, 44), StringAlignment.Near);
    g.SetClip(new Rectangle(Side, 80, Width - Side, Height - 92));
    if (items.Count > 0) { var c = Cell(sel); Pill(g, new RectangleF(hx, hy, c.Width, c.Height), Color.FromArgb(105, accent), 22); }
    for (int i = 0; i < items.Count; i++) {
      var r = Cell(i); if (r.Bottom < 80 || r.Top > Height) continue;
      var it = items[i];
      if (i != sel) Pill(g, r, Color.FromArgb(24, 255, 255, 255), 22);
      int x = r.X + 16;
      if (it.Swatch != null) Pill(g, new RectangleF(x, r.Y + 8, Tiles ? r.Width - 32 : 30, Tiles ? 90 : 30), it.Swatch.Value, 16);
      else if (it.Icon != null) {
        var at = Tiles ? new Rectangle(r.X + 8, r.Y + 8, r.Width - 16, 96) : new Rectangle(x, r.Y + 12, 32, 32);
        Bitmap small; if (!scaled.TryGetValue(it.Icon, out small) || small.Size != at.Size) scaled[it.Icon] = small = new Bitmap(it.Icon, at.Size);
        g.DrawImageUnscaled(small, at.Location);
      }
      bool art = it.Icon != null || it.Swatch != null;
      int tx = Tiles || !art ? x : x + 46, control = it.Num != null ? 250 : it.On != null ? 80 : 130;
      var text = new RectangleF(tx, Tiles ? r.Bottom - 28 : it.Hint != null ? r.Y + 7 : r.Y, r.Right - tx - (Tiles ? 8 : control), Tiles ? 22 : it.Hint != null ? 22 : r.Height);
      Glass.Text(g, it.Text, Glass.Body, Color.White, text, StringAlignment.Near);
      if (it.Hint != null) Glass.Text(g, it.Hint, Glass.Small, Color.Silver, new RectangleF(tx, r.Y + 29, text.Width, 20), StringAlignment.Near);
      if (it.On != null) {
        float goal = it.On() ? 1 : 0, v; if (!knobs.TryGetValue(it.Text, out v)) v = goal;
        v += (goal - v) * Glass.Ease(.3f); if (Math.Abs(goal - v) < .02f) v = goal; else anim.Start(); knobs[it.Text] = v;
        var sw = new RectangleF(r.Right - 60, r.Y + r.Height / 2 - 12, 44, 24);
        Pill(g, sw, goal > 0 ? Color.FromArgb(230, accent) : Color.FromArgb(90, 255, 255, 255), 24);
        Pill(g, new RectangleF(sw.X + 3 + v * 20, sw.Y + 3, 18, 18), Color.White, 18);
      } else if (it.Num != null) {
        var t = Track(r); float f = Math.Max(0, Math.Min(1, (it.Num() - it.Min) / (float)(it.Max - it.Min)));
        Pill(g, t, Color.FromArgb(70, 255, 255, 255), 6);
        Pill(g, new RectangleF(t.X, t.Y, Math.Max(6, t.Width * f), 6), Color.FromArgb(255, accent), 6);
        Pill(g, new RectangleF(t.X + t.Width * f - 8, t.Y - 5, 16, 16), Color.White, 16);
        Glass.Text(g, it.Num().ToString(), Glass.Body, Color.WhiteSmoke, new RectangleF(r.Right - 62, r.Y, 50, r.Height), StringAlignment.Far);
      } else if (it.Value != null) Glass.Text(g, it.Value(), Glass.Body, Color.WhiteSmoke, new RectangleF(r.Right - 200, r.Y, 186, r.Height), StringAlignment.Far);
    }
  }
}
static class Wallpaper {
  [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IImageFactory { [PreserveSig] int GetImage(Size size, int flags, out IntPtr bitmap); }
  [DllImport("shell32", CharSet = CharSet.Unicode, PreserveSig = false)] static extern void SHCreateItemFromParsingName(string path, IntPtr ctx, ref Guid id, [MarshalAs(UnmanagedType.Interface)] out IImageFactory f);
  [DllImport("gdi32")] static extern bool DeleteObject(IntPtr o);
  static readonly Dictionary<string, Image> thumbs = new Dictionary<string, Image>();
  static Bitmap blurred; public static Color Current = Color.FromArgb(122, 162, 247);
  public static bool IsVideo(string p) { return p.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase); }
  public static Image Thumb(string path) {
    Image img; lock (thumbs) if (thumbs.TryGetValue(path, out img)) return img;
    try {
      var id = typeof(IImageFactory).GUID; IImageFactory f; IntPtr bmp;
      SHCreateItemFromParsingName(path, IntPtr.Zero, ref id, out f);
      if (f.GetImage(new Size(480, 270), 0, out bmp) == 0) { img = Image.FromHbitmap(bmp); DeleteObject(bmp); }
    } catch (Exception) { /* no thumbnail codec for this file */ }
    lock (thumbs) return thumbs[path] = img ?? new Bitmap(16, 9);
  }
  public static Color Accent(Image img) {
    using (var s = new Bitmap(img, 32, 32)) {
      double r = 0, g = 0, b = 0, total = 0;
      for (int x = 0; x < 32; x++) for (int y = 0; y < 32; y++) {
        var p = s.GetPixel(x, y); double w = .05 + p.GetSaturation() * (1 - Math.Abs(p.GetBrightness() - .5));
        r += p.R * w; g += p.G * w; b += p.B * w; total += w;
      }
      return Color.FromArgb((int)(r / total), (int)(g / total), (int)(b / total));
    }
  }
  public static Color For(string path) {
    var hex = Config.Get("color:" + path, "");
    return hex.Length == 6 ? ColorTranslator.FromHtml("#" + hex) : Accent(Thumb(path));
  }
  public static Image Picture() { var p = Config.Get("current", ""); return File.Exists(p) ? Thumb(p) : null; }
  static Bitmap full; static string fullKey;
  public static Bitmap Screenful(Size size) {
    var path = Config.Get("current", ""); var key = path + size;
    if (key == fullKey) return full;
    full = new Bitmap(size.Width, size.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
    using (var g = Graphics.FromImage(full)) {
      g.Clear(Color.FromArgb(24, 24, 37));
      if (File.Exists(path)) {
        if (IsVideo(path)) g.DrawImage(Thumb(path), 0, 0, size.Width, size.Height);
        else using (var img = Image.FromFile(path)) g.DrawImage(img, 0, 0, size.Width, size.Height);
      }
    }
    fullKey = key; return full;
  }
  public static Bitmap Blurred() {
    if (blurred != null) return blurred;
    var p = Picture();
    using (var small = p == null ? new Bitmap(48, 27) : new Bitmap(p, 48, 27)) {
      blurred = new Bitmap(960, 540);
      using (var g = Graphics.FromImage(blurred)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(small, new Rectangle(-20, -12, 1000, 564)); }
    }
    return blurred;
  }
  public static void Set(string path) {
    if (!File.Exists(path)) return;
    var c = For(path);
    Config.V["current"] = path; Config.Save(); Current = c; blurred = null;
    try {
      if (IsVideo(path)) VideoWall.Play(path); else { VideoWall.Stop(); N.SystemParametersInfo(20, 0, path, 3); }
    } catch (Exception e) { MessageBox.Show("Wallpaper failed: " + e.Message, "WindowsTiled"); }
    if (Config.Get("accent", "0") != "1") return; // only touch Windows colors when allowed
    int abgr = unchecked((int)0xFF000000) | c.B << 16 | c.G << 8 | c.R;
    var palette = new byte[32]; double[] shade = { 1.6, 1.4, 1.2, 1, .85, .7, .55, 1 };
    for (int i = 0; i < 8; i++) {
      palette[i*4] = (byte)Math.Min(255, c.R * shade[i]); palette[i*4+1] = (byte)Math.Min(255, c.G * shade[i]); palette[i*4+2] = (byte)Math.Min(255, c.B * shade[i]);
    }
    const string root = @"Software\Microsoft\Windows\CurrentVersion\";
    Put(@"Control Panel\Desktop", "AutoColorization", 0);
    Put(@"Software\Microsoft\Windows\DWM", "AccentColor", abgr);
    Put(@"Software\Microsoft\Windows\DWM", "ColorizationColor", c.ToArgb());
    Put(root + @"Explorer\Accent", "AccentColorMenu", abgr);
    Put(root + @"Explorer\Accent", "StartColorMenu", abgr);
    Put(root + @"Explorer\Accent", "AccentPalette", palette);
    Put(root + @"Themes\Personalize", "ColorPrevalence", 1);
    IntPtr res; N.SendMessageTimeout((IntPtr)0xFFFF, 0x1A, IntPtr.Zero, "ImmersiveColorSet", 2, 200, out res);
  }
  static void Put(string key, string name, object value) { using (var k = Registry.CurrentUser.CreateSubKey(key)) k.SetValue(name, value); }
  static List<string> cache; static string cacheDir; static DateTime cacheAt;
  public static List<string> Files() {
    var dir = Config.Get("folder", Environment.GetFolderPath(Environment.SpecialFolder.MyPictures));
    if (dir == cacheDir && (DateTime.UtcNow - cacheAt).TotalSeconds < 15) return cache;
    var list = new List<string>();
    try {
      foreach (var f in Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories)) {
        var x = Path.GetExtension(f).ToLowerInvariant();
        if (x == ".jpg" || x == ".jpeg" || x == ".png" || x == ".bmp" || x == ".mp4") list.Add(f);
        if (list.Count == 60) break;
      }
    } catch (Exception) { /* folder missing or unreadable */ }
    cacheDir = dir; cacheAt = DateTime.UtcNow; return cache = list;
  }
  public static void Next() { var f = Files(); if (f.Count > 0) Set(f[(f.IndexOf(Config.Get("current", "")) + 1) % f.Count]); }
}
static class Pages {
  public static readonly string[] Tabs = { "General", "Appearance", "Wallpapers", "Tiling", "Animations", "Shortcuts", "Exclusions", "About" };
  static readonly Dictionary<string,Image> icons = new Dictionary<string,Image>();
  public static Image AppIcon(string path) {
    Image i; lock (icons) if (icons.TryGetValue(path, out i)) return i;
    try { i = Icon.ExtractAssociatedIcon(path).ToBitmap(); } catch (Exception) { i = null; }
    lock (icons) return icons[path] = i;
  }
  static string colorFor, waiting;
  static bool Match(string s, string q) { return s.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0; }
  public static void Launcher(GlassMenu menu) {
    var apps = new List<Item>(); var seen = new HashSet<string>();
    foreach (var root in new[] { Environment.SpecialFolder.StartMenu, Environment.SpecialFolder.CommonStartMenu }) {
      try {
        foreach (var f in Directory.GetFiles(Environment.GetFolderPath(root), "*.lnk", SearchOption.AllDirectories)) {
          var path = f; var name = Path.GetFileNameWithoutExtension(f);
          if (!seen.Add(name)) continue;
          var icon = AppIcon(f);
          apps.Add(new Item { Text = name, Icon = icon, Go = () => { menu.Hide(); Config.V["use:" + name] = (Config.Int("use:" + name, 0) + 1).ToString(); Config.Save(); Manager.Start(path); } });
        }
      } catch (Exception) { /* unreadable start menu folder */ }
    }
    apps.Sort((a, b) => { int c = Config.Int("use:" + b.Text, 0) - Config.Int("use:" + a.Text, 0); return c != 0 ? c : string.Compare(a.Text, b.Text, StringComparison.OrdinalIgnoreCase); });
    menu.Open(new[] { "Apps" }, 0, false, (t, q) => apps.FindAll(a => Match(a.Text, q)));
  }
  public static void Settings(GlassMenu menu, Manager manager, Action changed, int tab) {
    colorFor = waiting = null;
    menu.Open(Tabs, tab, false, (t, q) => {
      if (t == 2 && colorFor != null) return Colors(q);
      var list = Page(t, menu, manager, changed);
      if (q.Length > 0 && t != 2) { list = new List<Item>(); for (int p = 0; p < Tabs.Length; p++) if (p != 2) list.AddRange(Page(p, menu, manager, changed)); }
      return list.FindAll(i => Match(i.Text, q));
    });
  }
  static List<Item> Page(int t, GlassMenu menu, Manager m, Action changed) {
    Action none = () => { };
    switch (Tabs[t]) {
      case "General": return new List<Item> {
        Toggle("Start with Windows", "autostart", "0", () => Config.Autostart(Config.Get("autostart", "0") == "1", Application.ExecutablePath)),
        Number("Change wallpaper every (minutes)", "minutes", 0, 0, 240, 5, changed) };
      case "Appearance": return new List<Item> {
        Number("Glass tint %", "glass", 65, 20, 95, 5, none), Number("Corner radius", "radius", 18, 4, 30, 2, () => Glass.Blur(menu)),
        Toggle("Set Windows accent color", "accent", "0", () => Wallpaper.Set(Config.Get("current", ""))) };
      case "Wallpapers": var walls = Walls(menu); walls.Insert(0, new Item { Text = "Choose folder…", Swatch = Color.FromArgb(60, 255, 255, 255), Go = () => { using (var d = new FolderBrowserDialog()) if (d.ShowDialog() == DialogResult.OK) { Config.V["folder"] = d.SelectedPath; Config.Save(); } } }); return walls;
      case "Tiling": return new List<Item> {
        Toggle("Automatic tiling", "tiling", "1", m.Queue), Number("Window gap", "gap", 8, 0, 60, 2, m.Queue),
        Number("First split %", "ratio", 50, 20, 80, 5, m.Queue),
        new Item { Text = "Reset split sizes", Hint = "Undo manual resizing", Go = m.ResetSplits } };
      case "Animations": return new List<Item> {
        Toggle("Smooth animations", "anim", "1", none), Number("Animation speed %", "speed", 100, 50, 250, 10, none),
        Toggle("Pause video behind the canvas", "pausevideo", "1", none) };
      case "Shortcuts": return Keys_(menu, m);
      case "Exclusions": return Excluded(m);
      default: return new List<Item> {
        new Item { Text = "WindowsTiled 3.0", Hint = "GPL-2.0. Look ported from gentoolarp-shell." },
        new Item { Text = "Open settings folder", Go = () => Manager.Start(Config.Dir) } };
    }
  }
  static readonly List<string> running = new List<string>(); static DateTime runningAt;
  static List<Item> Excluded(Manager m) {
    var names = new SortedDictionary<string,bool>();
    var off = new List<string>(Config.Get("exclude", "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries));
    foreach (var n in off) names[n] = true;
    if ((DateTime.UtcNow - runningAt).TotalSeconds > 10) {
      running.Clear(); runningAt = DateTime.UtcNow;
      foreach (var p in System.Diagnostics.Process.GetProcesses()) using (p) if (p.MainWindowHandle != IntPtr.Zero) running.Add(p.ProcessName);
    }
    foreach (var n in running) names[n] = true;
    var list = new List<Item>();
    foreach (var key in names.Keys) { var n = key; list.Add(new Item { Text = n, Hint = "On = never tile this app", On = () => off.Contains(n), Go = () => { if (!off.Remove(n)) off.Add(n); Config.V["exclude"] = string.Join(";", off.ToArray()); Config.Save(); m.Queue(); } }); }
    return list;
  }
  static Item Toggle(string text, string key, string def, Action after) {
    return new Item { Text = text, On = () => Config.Get(key, def) == "1", Go = () => { Config.V[key] = Config.Get(key, def) == "1" ? "0" : "1"; Config.Save(); after(); } };
  }
  static Item Number(string text, string key, int def, int min, int max, int by, Action after) {
    return new Item { Text = text, Num = () => Config.Int(key, def), Min = min, Max = max, By = by, Step = d => { Config.V[key] = Math.Max(min, Math.Min(max, Config.Int(key, def) + d * by)).ToString(); Config.Save(); after(); } };
  }
  static List<Item> Walls(GlassMenu menu) {
    return Wallpaper.Files().ConvertAll(f => new Item { Text = (Wallpaper.IsVideo(f) ? "▶ " : "") + Path.GetFileNameWithoutExtension(f) + "  (Del: color)", Icon = Wallpaper.Thumb(f), Go = () => Wallpaper.Set(f), Alt = () => colorFor = f });
  }
  static List<Item> Colors(string hex) {
    Action<string> pick = h => { if (h == null) Config.V.Remove("color:" + colorFor); else Config.V["color:" + colorFor] = h; Config.Save(); Wallpaper.Set(colorFor); colorFor = null; };
    var list = new List<Item> { new Item { Text = "Auto from wallpaper", Go = () => pick(null) } };
    int n; if (hex.Length == 6 && int.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out n)) list.Add(new Item { Text = "Use #" + hex, Swatch = ColorTranslator.FromHtml("#" + hex), Go = () => pick(hex) });
    foreach (var h in "F7768E,FF9E64,E0AF68,9ECE6A,00A466,73DACA,0DB9D7,4FC3F7,7AA2F7,AD8EE6,B075C9,FF79C6,D60404,666666".Split(',')) { var v = h; list.Add(new Item { Text = "#" + v, Swatch = ColorTranslator.FromHtml("#" + v), Go = () => pick(v) }); }
    return list;
  }
  static List<Item> Keys_(GlassMenu menu, Manager m) {
    var list = new List<Item>();
    for (int i = 0; i < Config.Binds.GetLength(0); i++) {
      string a = Config.Binds[i,0], d = Config.Binds[i,1];
      list.Add(new Item { Text = a, Value = () => waiting == a ? "press new keys…" : Config.Get("bind " + a, d),
        Go = () => { waiting = a; m.Capture = combo => { if (combo.Length > 0) Config.V["bind " + a] = combo; Config.Save(); waiting = null; m.Reload(); menu.Reload(); }; } });
    }
    return list;
  }
}
