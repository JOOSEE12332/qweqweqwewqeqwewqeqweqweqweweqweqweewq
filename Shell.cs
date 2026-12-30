using System;
using System.Diagnostics;
using System.IO;
using System.Text;
// Talks to shell\WindowsTiledShell.exe, which draws gentoolarp-shell's own QML.
static class Shell {
  static readonly string Exe = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "shell", "WindowsTiledShell.exe");
  static Process p;
  public static Action<string> Picked;
  public static Action<string> Asked;
  public static bool Running { get { return p != null && !p.HasExited; } }
  public static bool Owns(uint pid) { return Running && p.Id == pid; }
  public static void Tell(string line) { if (Running) Send(line); }
  public static bool Start() {
    if (p != null && !p.HasExited) return true;
    if (!File.Exists(Exe)) return false;
    try {
      p = Process.Start(new ProcessStartInfo(Exe) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8 });
      p.OutputDataReceived += (s, e) => { if (e.Data == null) return; if (e.Data.StartsWith("wall ") && Picked != null) Picked(e.Data.Substring(5)); else if (Asked != null) Asked(e.Data); };
      p.BeginOutputReadLine();
      return true;
    } catch (Exception) { p = null; return false; } // the built-in menus take over
  }
  public static bool Send(string command) {
    if (!Start()) return false;
    try { N.AllowSetForegroundWindow(p.Id); p.StandardInput.WriteLine(command); p.StandardInput.Flush(); return true; }
    catch (IOException) { return false; }
  }
  public static void Stop() {
    try { if (p != null && !p.HasExited) p.Kill(); } catch (Exception) { /* already gone */ }
    p = null;
  }
}
