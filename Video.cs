using System;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
static class VideoWall {
  static Window win; static MediaElement media;
  public static void Play(string path) {
    Stop();
    var progman = N.FindWindow("Progman", null);
    N.PostMessage(progman, 0x052C, (IntPtr)0xD, (IntPtr)1); Thread.Sleep(300);
    var host = N.FindWindowEx(progman, IntPtr.Zero, "WorkerW", null); // Windows 11 24H2+
    if (host == IntPtr.Zero) N.EnumWindows((h, l) => {
      if (N.FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero) host = N.FindWindowEx(IntPtr.Zero, h, "WorkerW", null);
      return true;
    }, IntPtr.Zero);
    if (host == IntPtr.Zero) throw new InvalidOperationException("Desktop layer not found");
    media = new MediaElement { LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Manual, Stretch = Stretch.UniformToFill, IsMuted = true };
    var m = media;
    m.MediaEnded += (s, e) => { m.Position = TimeSpan.FromMilliseconds(1); m.Play(); };
    win = new Window { WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, ShowActivated = false, Background = Brushes.Black, Content = media };
    var hwnd = new WindowInteropHelper(win).EnsureHandle();
    N.SetParent(hwnd, host); win.Show();
    var all = System.Windows.Forms.SystemInformation.VirtualScreen; var main = System.Windows.Forms.Screen.PrimaryScreen.Bounds;
    N.SetWindowPos(hwnd, IntPtr.Zero, main.X - all.X, main.Y - all.Y, main.Width, main.Height, 0x14);
    media.Source = new Uri(path); media.Play();
  }
  public static void Pause(bool on) { if (media == null) return; if (on) media.Pause(); else media.Play(); }
  public static void Stop() { if (win != null) { media.Close(); win.Close(); win = null; media = null; } }
}
