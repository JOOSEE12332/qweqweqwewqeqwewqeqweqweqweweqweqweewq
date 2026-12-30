using System;
using System.Runtime.InteropServices;
using System.Text;
static class N {
  [DllImport("user32")] public static extern bool AllowSetForegroundWindow(int pid);
  [DllImport("shell32")] public static extern int SHQueryUserNotificationState(out int s);
  [DllImport("user32")] public static extern bool IsHungAppWindow(IntPtr h);
  [DllImport("dwmapi")] public static extern int DwmFlush();
  [DllImport("kernel32")] public static extern uint GetCurrentThreadId();
  [StructLayout(LayoutKind.Sequential, Pack=1)] public struct THUMB { public uint flags; public RECT dest, src; public byte opacity; public int visible, clientOnly; }
  [DllImport("dwmapi")] public static extern int DwmRegisterThumbnail(IntPtr dest, IntPtr src, out IntPtr id);
  [DllImport("dwmapi")] public static extern int DwmUnregisterThumbnail(IntPtr id);
  [DllImport("dwmapi")] public static extern int DwmUpdateThumbnailProperties(IntPtr id, ref THUMB p);
  [DllImport("dwmapi")] public static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int size);
  [DllImport("user32", CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32", CharSet=CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string t);
  [DllImport("user32", CharSet=CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr p, IntPtr after, string c, string t);
  [DllImport("user32")] public static extern IntPtr SetParent(IntPtr child, IntPtr parent);
  [DllImport("user32")] public static extern bool PostThreadMessage(uint t, uint m, IntPtr w, IntPtr l);
  public struct RECT { public int L, T, R, B; }
  public struct KB { public uint vk, scan, flags, time; public IntPtr extra; }
  public delegate IntPtr Hook(int code, IntPtr w, IntPtr l);
  public delegate bool EnumProc(IntPtr h, IntPtr l);
  public delegate void WinEvent(IntPtr hook, uint ev, IntPtr h, int obj, int child, uint thread, uint time);
  [DllImport("user32")] public static extern IntPtr SetWindowsHookEx(int id, Hook f, IntPtr mod, uint tid);
  [DllImport("user32")] public static extern bool UnhookWindowsHookEx(IntPtr h);
  [DllImport("user32")] public static extern IntPtr CallNextHookEx(IntPtr h, int c, IntPtr w, IntPtr l);
  [DllImport("kernel32", CharSet=CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string n);
  [DllImport("user32")] public static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr mod, WinEvent f, uint pid, uint tid, uint flags);
  [DllImport("user32")] public static extern short GetAsyncKeyState(int k);
  [DllImport("user32")] public static extern void keybd_event(byte vk, byte scan, uint flags, IntPtr extra);
  [DllImport("user32")] public static extern bool EnumWindows(EnumProc f, IntPtr l);
  [DllImport("user32")] public static extern bool IsWindow(IntPtr h);
  [DllImport("user32")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32")] public static extern bool IsIconic(IntPtr h);
  [DllImport("user32")] public static extern bool IsZoomed(IntPtr h);
  [DllImport("user32")] public static extern IntPtr GetWindow(IntPtr h, uint cmd);
  [DllImport("user32")] public static extern int GetWindowLong(IntPtr h, int i);
  [DllImport("user32", CharSet=CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
  [DllImport("user32")] public static extern int GetWindowTextLength(IntPtr h);
  [DllImport("user32")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int ht, uint flags);
  [DllImport("user32")] public static extern bool ShowWindow(IntPtr h, int cmd);
  [DllImport("user32")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32")] public static extern IntPtr WindowFromPoint(System.Drawing.Point p);
  [DllImport("user32")] public static extern IntPtr GetAncestor(IntPtr h, uint flags);
  [DllImport("user32")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
  [DllImport("user32")] public static extern bool SetProcessDpiAwarenessContext(IntPtr v);
  [DllImport("user32", CharSet=CharSet.Unicode)] public static extern bool SystemParametersInfo(uint a, uint b, string c, uint d);
  [DllImport("user32", CharSet=CharSet.Unicode)] public static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, string l, uint f, uint t, out IntPtr r);
  [DllImport("dwmapi")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT v, int size);
  [DllImport("dwmapi")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int size);
}
