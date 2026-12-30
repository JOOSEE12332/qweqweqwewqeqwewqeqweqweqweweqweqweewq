using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
static class Glass {
  [StructLayout(LayoutKind.Sequential)] struct Accent { public int State, Flags, Color, Anim; }
  [StructLayout(LayoutKind.Sequential)] struct Data { public int Attr; public IntPtr Ptr; public int Size; }
  [DllImport("user32")] static extern int SetWindowCompositionAttribute(IntPtr h, ref Data d);
  public static readonly Font Body = new Font("Segoe UI", 15, GraphicsUnit.Pixel), Small = new Font("Segoe UI", 12, GraphicsUnit.Pixel), Title = new Font("Segoe UI Semibold", 18, GraphicsUnit.Pixel);
  public static int Radius { get { return Config.Int("radius", 18); } }
  public static float Ease(float k) { // 1 = jump straight to the target
    if (Config.Get("anim", "1") != "1" || !SystemInformation.IsMenuAnimationEnabled) return 1;
    return Math.Min(1, k * Config.Int("speed", 100) / 100f);
  }
  public static void Blur(Form f) { // real blur of whatever is behind the window (Windows 10 and 11)
    var p = Marshal.AllocHGlobal(16);
    Marshal.StructureToPtr(new Accent { State = 3 }, p, false);
    var d = new Data { Attr = 19, Ptr = p, Size = 16 };
    SetWindowCompositionAttribute(f.Handle, ref d);
    Marshal.FreeHGlobal(p);
    using (var path = GlassMenu.Round(new RectangleF(0, 0, f.Width, f.Height), Radius * 2 + 1)) f.Region = new Region(path);
  }
  public static void Panel(Graphics g, RectangleF r, float radius, Color tint, Brush frost) {
    if (r.Width < 2 || r.Height < 2) return;
    float d = Math.Max(2, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
    for (int i = 3; i > 0; i--) { var s = RectangleF.Inflate(r, i * 3, i * 3); s.Offset(0, 5); using (var p = GlassMenu.Round(s, d + i * 6)) using (var b = new SolidBrush(Color.FromArgb(12, 0, 0, 0))) g.FillPath(b, p); }
    using (var path = GlassMenu.Round(r, d)) {
      if (frost != null) g.FillPath(frost, path);
      using (var b = new SolidBrush(tint)) g.FillPath(b, path);
      var bounds = RectangleF.Inflate(r, 1, 1);
      using (var sheen = new LinearGradientBrush(bounds, Color.FromArgb(36, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 75f)) g.FillPath(sheen, path);
      using (var edge = new LinearGradientBrush(bounds, Color.FromArgb(140, 255, 255, 255), Color.FromArgb(25, 255, 255, 255), 60f)) using (var pen = new Pen(edge, 1.2f)) g.DrawPath(pen, path);
    }
  }
  public static void Text(Graphics g, string s, Font f, Color c, RectangleF r, StringAlignment h) {
    using (var b = new SolidBrush(c)) using (var sf = new StringFormat(StringFormatFlags.NoWrap) { Alignment = h, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter }) g.DrawString(s, f, b, r, sf);
  }
}
// Ticks once per screen refresh while running.
class FrameClock {
  volatile int run; bool on; public bool On { get { return on; } } readonly Control owner; public Action Tick;
  public FrameClock(Control c) { owner = c; }
  public void Start() {
    if (on) return; on = true; int id = ++run; var handle = owner.Handle;
    new Thread(() => {
      try { while (id == run) { N.DwmFlush(); owner.Invoke((Action)(() => { if (id == run) Tick(); })); } }
      catch (InvalidOperationException) { on = false; }
    }) { IsBackground = true }.Start();
  }
  public void Stop() { on = false; run++; }
}
