using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Win32;
static class Config {
  public static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WindowsTiled");
  static readonly string Ini = Path.Combine(Dir, "settings.ini");
  public static readonly Dictionary<string,string> V = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  public static readonly string[,] Binds = {{"terminal","Win+Q"},{"close","Win+C"},{"kill","Win+Shift+Q"},{"files","Win+E"},{"browser","Win+B"},{"float","Win+V"},{"launcher","Win+R"},{"launcher2","Alt+Space"},{"canvas","Win+I"},{"fullscreen","Win+F"},{"split","Win+J"},{"wallpapers","Win+W"},{"next wallpaper","Win+Shift+W"},{"settings","Win+Oemcomma"},{"gamemode","Win+G"},{"scratchpad","Win+S"},{"send scratchpad","Win+Shift+S"},{"exit","Win+M"},{"focus left","Win+Left"},{"swap left","Win+Shift+Left"},{"focus right","Win+Right"},{"swap right","Win+Shift+Right"},{"focus up","Win+Up"},{"swap up","Win+Shift+Up"},{"focus down","Win+Down"},{"swap down","Win+Shift+Down"}};
  public static string Get(string k, string d) { string v; return V.TryGetValue(k, out v) ? v : d; }
  public static int Int(string k, int d) { int v; return int.TryParse(Get(k, ""), out v) ? v : d; }
  public static void Load() {
    Directory.CreateDirectory(Dir);
    if (File.Exists(Ini)) foreach (var line in File.ReadAllLines(Ini)) {
      int i = line.IndexOf('=');
      if (i > 0) V[line.Substring(0, i)] = line.Substring(i + 1);
    }
  }
  public static void Save() {
    var lines = new List<string>();
    foreach (var p in V) lines.Add(p.Key + "=" + p.Value);
    File.WriteAllLines(Ini, lines);
  }
  public static void Autostart(bool on, string exe) {
    using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")) {
      if (on) k.SetValue("WindowsTiled", "\"" + exe + "\""); else k.DeleteValue("WindowsTiled", false);
    }
  }
}
