using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Windows.Forms;
class CanvasView : Form {
  class Card { public IntPtr H, Thumb; public RectangleF World; public string Title; }
  readonly List<Card> cards = new List<Card>();
  readonly Dictionary<IntPtr, RectangleF> memory = new Dictionary<IntPtr, RectangleF>();
  readonly FrameClock anim; TextureBrush frost; Bitmap back; DateTime tick;
  float x, y, z = 1, tx, ty, tz = 1; bool closing; IntPtr chosen; Card held; Point last, pressed;
  public CanvasView() {
    FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; DoubleBuffered = true; KeyPreview = true;
    StartPosition = FormStartPosition.Manual;
    anim = new FrameClock(this) { Tick = Step };
    Deactivate += (s, e) => { if (Visible && !closing) Leave(IntPtr.Zero); };
  }
  public void Toggle(List<IntPtr> windows) {
    if (Visible) { Leave(IntPtr.Zero); return; }
    var screen = Screen.FromPoint(Cursor.Position).Bounds; Bounds = screen;
    x = y = tx = ty = 0; z = tz = 1; closing = false; chosen = IntPtr.Zero; held = null;
    back = Wallpaper.Screenful(screen.Size);
    if (frost != null) { frost.Image.Dispose(); frost.Dispose(); }
    using (var blur = new Bitmap(Wallpaper.Blurred(), screen.Size)) frost = new TextureBrush((Bitmap)blur.Clone());
    if (Config.Get("pausevideo", "1") == "1") VideoWall.Pause(true);
    tick = DateTime.UtcNow;
    Show(); Activate(); N.SetForegroundWindow(Handle);
    foreach (var h in windows) {
      IntPtr thumb; if (N.DwmRegisterThumbnail(Handle, h, out thumb) != 0) continue;
      N.RECT r; N.GetWindowRect(h, out r); RectangleF w;
      if (!memory.TryGetValue(h, out w)) w = new RectangleF(r.L - screen.X, r.T - screen.Y, r.R - r.L, r.B - r.T);
      var title = new StringBuilder(128); N.GetWindowText(h, title, 128);
      cards.Add(new Card { H = h, Thumb = thumb, World = w, Title = title.ToString() });
    }
    Fit(); anim.Start();
  }
  void Fit() {
    if (cards.Count == 0) { tz = 1; tx = ty = 0; return; }
    var all = cards[0].World; foreach (var c in cards) all = RectangleF.Union(all, c.World);
    tz = Math.Min(.75f, Math.Min(Width / (all.Width + 200), Height / (all.Height + 200)));
    tx = all.X + all.Width / 2 - Width / 2 / tz; ty = all.Y + all.Height / 2 - Height / 2 / tz;
  }
  RectangleF View(Card c) { return new RectangleF((c.World.X - x) * z, (c.World.Y - y) * z, c.World.Width * z, c.World.Height * z); }
  void Step() {
    var now = DateTime.UtcNow; float frames = Math.Min(4, (float)(now - tick).TotalMilliseconds / 16.7f); tick = now;
    float k = Glass.Ease(1 - (float)Math.Pow(.8, Math.Max(.2f, frames)));
    x += (tx - x) * k; y += (ty - y) * k; z += (tz - z) * k;
    bool done = Math.Abs(tx - x) < 1 && Math.Abs(ty - y) < 1 && Math.Abs(tz - z) < .003f && MouseButtons == MouseButtons.None;
    if (done) { x = tx; y = ty; z = tz; anim.Stop(); }
    foreach (var c in cards) {
      var v = View(c);
      var p = new N.THUMB { flags = 1 | 4 | 8, opacity = 240, visible = 1, dest = new N.RECT { L = (int)v.X, T = (int)v.Y, R = (int)v.Right, B = (int)v.Bottom } };
      N.DwmUpdateThumbnailProperties(c.Thumb, ref p);
    }
    Invalidate();
    if (done && closing) {
      foreach (var c in cards) { memory[c.H] = c.World; N.DwmUnregisterThumbnail(c.Thumb); }
      cards.Clear(); Hide(); VideoWall.Pause(false);
      if (chosen != IntPtr.Zero) N.SetForegroundWindow(chosen);
    }
  }
  void Leave(IntPtr target) {
    closing = true; chosen = target; tz = 1; tx = ty = 0;
    var c = cards.Find(o => o.H == target);
    if (c != null) { tx = c.World.X + c.World.Width / 2 - Width / 2; ty = c.World.Y + c.World.Height / 2 - Height / 2; }
    anim.Start();
  }
  void Go() { tick = DateTime.UtcNow; anim.Start(); }
  Card At(Point p) { return cards.FindLast(c => View(c).Contains(p)); }
  protected override void OnMouseDown(MouseEventArgs e) { last = pressed = e.Location; held = e.Button == MouseButtons.Left ? At(e.Location) : null; }
  protected override void OnMouseMove(MouseEventArgs e) {
    if (e.Button == MouseButtons.None || closing) return;
    float dx = (e.X - last.X) / z, dy = (e.Y - last.Y) / z; last = e.Location;
    if (held != null) held.World.Offset(dx, dy); else { x = tx -= dx; y = ty -= dy; }
    Go();
  }
  protected override void OnMouseUp(MouseEventArgs e) {
    if (held != null && Math.Abs(e.X - pressed.X) + Math.Abs(e.Y - pressed.Y) < 6) Leave(held.H);
    held = null;
  }
  protected override void OnMouseWheel(MouseEventArgs e) {
    float next = Math.Max(.08f, Math.Min(1f, tz * (e.Delta > 0 ? 1.2f : 1 / 1.2f)));
    tx += e.X / tz - e.X / next; ty += e.Y / tz - e.Y / next; tz = next; Go();
  }
  protected override bool ProcessCmdKey(ref Message m, Keys k) {
    if (k == Keys.Escape) Leave(IntPtr.Zero);
    else if (k == Keys.Space || k == Keys.Home) Fit();
    else if (k == Keys.Left) tx -= 200; else if (k == Keys.Right) tx += 200;
    else if (k == Keys.Up) ty -= 200; else if (k == Keys.Down) ty += 200;
    else return base.ProcessCmdKey(ref m, k);
    Go(); return true;
  }
  protected override void OnPaintBackground(PaintEventArgs e) { }
  protected override void OnPaint(PaintEventArgs e) {
    var g = e.Graphics; if (back == null) return;
    g.CompositingMode = CompositingMode.SourceCopy; g.DrawImageUnscaled(back, 0, 0); g.CompositingMode = CompositingMode.SourceOver;
    g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
    foreach (var c in cards) {
      var v = View(c);
      if (anim.On) { using (var b = new SolidBrush(Color.FromArgb(175, 20, 22, 36))) g.FillRectangle(b, v.X - 10, v.Y - 34, v.Width + 20, v.Height + 44); }
      else Glass.Panel(g, RectangleF.FromLTRB(v.X - 10, v.Y - 34, v.Right + 10, v.Bottom + 10), Glass.Radius, Color.FromArgb(95, 20, 22, 36), frost);
      Glass.Text(g, c.Title, Glass.Body, Color.White, new RectangleF(v.X, v.Y - 30, v.Width, 26), StringAlignment.Near);
    }
  }
}
