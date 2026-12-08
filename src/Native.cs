using System;
using System.Runtime.InteropServices;

namespace TsMouse
{
  /// <summary>Win32 API 封装：模拟输入、全局热键、窗口操作。</summary>
  internal static class Native
  {
    public const int WM_HOTKEY = 0x0312;
    public const int WM_NCLBUTTONDOWN = 0x00A1;
    public const int HTCAPTION = 2;
    public const int SW_RESTORE = 9;
    public const int CS_DROPSHADOW = 0x00020000;

    public const uint INPUT_MOUSE = 0;
    public const uint INPUT_KEYBOARD = 1;

    public const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
    public const uint MOUSEEVENTF_LEFTUP = 0x0004;
    public const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
    public const uint MOUSEEVENTF_RIGHTUP = 0x0010;
    public const uint MOUSEEVENTF_MIDDLEDOWN = 0x0020;
    public const uint MOUSEEVENTF_MIDDLEUP = 0x0040;
    public const uint MOUSEEVENTF_XDOWN = 0x0080;
    public const uint MOUSEEVENTF_XUP = 0x0100;

    public const uint KEYEVENTF_KEYUP = 0x0002;
    public const uint KEYEVENTF_EXTENDEDKEY = 0x0001;

    public const uint XBUTTON1 = 0x0001;
    public const uint XBUTTON2 = 0x0002;

    public const uint MOD_ALT = 0x0001;
    public const uint MOD_CONTROL = 0x0002;
    public const uint MOD_SHIFT = 0x0004;
    public const uint MOD_NOREPEAT = 0x4000;

    [StructLayout(LayoutKind.Sequential)]
    public struct INPUT
    {
      public uint type;
      public INPUTUNION U;
    }

    [StructLayout(LayoutKind.Explicit)]
    public struct INPUTUNION
    {
      [FieldOffset(0)] public MOUSEINPUT mi;
      [FieldOffset(0)] public KEYBDINPUT ki;
      [FieldOffset(0)] public HARDWAREINPUT hi;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MOUSEINPUT
    {
      public int dx;
      public int dy;
      public int mouseData;
      public uint dwFlags;
      public uint time;
      public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct KEYBDINPUT
    {
      public ushort wVk;
      public ushort wScan;
      public uint dwFlags;
      public uint time;
      public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct HARDWAREINPUT
    {
      public uint uMsg;
      public ushort wParamL;
      public ushort wParamH;
    }

    [DllImport("user32.dll", SetLastError = true)]
    public static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll")]
    public static extern ushort MapVirtualKey(uint uCode, uint uMapType);

    [DllImport("winmm.dll")]
    public static extern uint timeBeginPeriod(uint uPeriod);

    [DllImport("winmm.dll")]
    public static extern uint timeEndPeriod(uint uPeriod);

    [DllImport("user32.dll")]
    public static extern bool ReleaseCapture();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr FindWindow(string className, string windowName);

    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT
    {
      public int X;
      public int Y;
    }

    public const uint GA_ROOT = 2;

    [DllImport("user32.dll")]
    public static extern IntPtr WindowFromPoint(POINT point);

    [DllImport("user32.dll")]
    public static extern IntPtr GetAncestor(IntPtr hwnd, uint gaFlags);

    /// <summary>发送一次鼠标按键事件；返回 false 表示被系统拒绝。</summary>
    public static bool SendMouse(uint flags, uint mouseData, INPUT[] buffer)
    {
      buffer[0] = default(INPUT);
      buffer[0].type = INPUT_MOUSE;
      buffer[0].U.mi.dwFlags = flags;
      buffer[0].U.mi.mouseData = (int)mouseData;
      return SendInput(1, buffer, Marshal.SizeOf(typeof(INPUT))) == 1;
    }

    /// <summary>发送一次键盘按键事件（同时填虚拟键与扫描码，兼容性更好）。</summary>
    public static bool SendKey(uint vk, bool down, INPUT[] buffer)
    {
      buffer[0] = default(INPUT);
      buffer[0].type = INPUT_KEYBOARD;
      buffer[0].U.ki.wVk = (ushort)vk;
      buffer[0].U.ki.wScan = MapVirtualKey(vk, 0);
      uint flags = down ? 0u : KEYEVENTF_KEYUP;
      if (IsExtendedKey(vk)) flags |= KEYEVENTF_EXTENDEDKEY;
      buffer[0].U.ki.dwFlags = flags;
      return SendInput(1, buffer, Marshal.SizeOf(typeof(INPUT))) == 1;
    }

    /// <summary>方向键、编辑键、小键盘除号等需要扩展键标志。</summary>
    public static bool IsExtendedKey(uint vk)
    {
      switch (vk)
      {
        case 0x21: // PageUp
        case 0x22: // PageDown
        case 0x23: // End
        case 0x24: // Home
        case 0x25: // Left
        case 0x26: // Up
        case 0x27: // Right
        case 0x28: // Down
        case 0x2D: // Insert
        case 0x2E: // Delete
        case 0x2C: // PrintScreen
        case 0x5B: // LWin
        case 0x5C: // RWin
        case 0x5D: // Apps
        case 0x6F: // Numpad /
        case 0x90: // NumLock
        case 0xA3: // Right Ctrl
        case 0xA5: // Right Alt
          return true;
        default:
          return false;
      }
    }
  }
}
