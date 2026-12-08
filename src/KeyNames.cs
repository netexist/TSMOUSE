using System;
using System.Windows.Forms;

namespace TsMouse
{
  /// <summary>全局热键修饰键（数值与 Win32 MOD_* 对应）。</summary>
  [Flags]
  internal enum HotkeyMods
  {
    None = 0,
    Alt = 1,
    Ctrl = 2,
    Shift = 4
  }

  /// <summary>一个快捷键组合：修饰键 + 主键。</summary>
  internal struct Hotkey
  {
    public HotkeyMods Mods;
    public Keys Key;

    public Hotkey(HotkeyMods mods, Keys key)
    {
      Mods = mods;
      Key = key;
    }

    public bool IsEmpty
    {
      get { return Key == Keys.None; }
    }

    public override string ToString()
    {
      return KeyNames.HotkeyText(this);
    }
  }

  /// <summary>按键名称、热键格式化与合法性判断。</summary>
  internal static class KeyNames
  {
    public static bool IsModifier(Keys key)
    {
      return key == Keys.ControlKey || key == Keys.LControlKey || key == Keys.RControlKey
          || key == Keys.ShiftKey || key == Keys.LShiftKey || key == Keys.RShiftKey
          || key == Keys.Menu || key == Keys.LMenu || key == Keys.RMenu
          || key == Keys.LWin || key == Keys.RWin;
    }

    public static HotkeyMods ModsFromKeys(Keys keys)
    {
      HotkeyMods mods = HotkeyMods.None;
      if ((keys & Keys.Control) == Keys.Control) mods |= HotkeyMods.Ctrl;
      if ((keys & Keys.Alt) == Keys.Alt) mods |= HotkeyMods.Alt;
      if ((keys & Keys.Shift) == Keys.Shift) mods |= HotkeyMods.Shift;
      return mods;
    }

    public static string ModsText(HotkeyMods mods)
    {
      string text = "";
      if ((mods & HotkeyMods.Ctrl) != 0) text += "Ctrl + ";
      if ((mods & HotkeyMods.Alt) != 0) text += "Alt + ";
      if ((mods & HotkeyMods.Shift) != 0) text += "Shift + ";
      if (text.EndsWith(" + ")) text = text.Substring(0, text.Length - 3);
      return text;
    }

    public static string HotkeyText(Hotkey hk)
    {
      if (hk.IsEmpty) return "未设置";
      string mods = ModsText(hk.Mods);
      if (mods.Length == 0) return ToText(hk.Key);
      return mods + " + " + ToText(hk.Key);
    }

    /// <summary>全局热键规则：必须带修饰键，或者使用 F1–F24。</summary>
    public static bool IsValidGlobalHotkey(Hotkey hk)
    {
      if (hk.IsEmpty) return true;
      if (IsModifier(hk.Key)) return false;
      if (hk.Mods != HotkeyMods.None) return true;
      return hk.Key >= Keys.F1 && hk.Key <= Keys.F24;
    }

    /// <summary>把 Keys 枚举转成界面上好读的中文/英文名。</summary>
    public static string ToText(Keys key)
    {
      if (key >= Keys.A && key <= Keys.Z) return ((char)key).ToString();
      if (key >= Keys.D0 && key <= Keys.D9) return ((char)key).ToString();
      if (key >= Keys.NumPad0 && key <= Keys.NumPad9) return "小键盘" + (key - Keys.NumPad0);
      if (key >= Keys.F1 && key <= Keys.F24) return "F" + (key - Keys.F1 + 1);

      switch (key)
      {
        case Keys.None: return "未设置";
        case Keys.Space: return "空格";
        case Keys.Enter: return "回车";
        case Keys.Tab: return "Tab";
        case Keys.Escape: return "Esc";
        case Keys.Back: return "退格";
        case Keys.Delete: return "Delete";
        case Keys.Insert: return "Insert";
        case Keys.Home: return "Home";
        case Keys.End: return "End";
        case Keys.Prior: return "PgUp";
        case Keys.Next: return "PgDn";
        case Keys.Up: return "↑";
        case Keys.Down: return "↓";
        case Keys.Left: return "←";
        case Keys.Right: return "→";
        case Keys.CapsLock: return "CapsLock";
        case Keys.NumLock: return "NumLock";
        case Keys.Scroll: return "ScrollLock";
        case Keys.PrintScreen: return "PrintScreen";
        case Keys.Pause: return "Pause";
        case Keys.Apps: return "菜单键";
        case Keys.LWin: return "Win";
        case Keys.RWin: return "Win";
        case Keys.ControlKey: return "Ctrl";
        case Keys.LControlKey: return "Ctrl";
        case Keys.RControlKey: return "右Ctrl";
        case Keys.ShiftKey: return "Shift";
        case Keys.LShiftKey: return "左Shift";
        case Keys.RShiftKey: return "右Shift";
        case Keys.Menu: return "Alt";
        case Keys.LMenu: return "左Alt";
        case Keys.RMenu: return "右Alt";
        case Keys.Multiply: return "小键盘*";
        case Keys.Add: return "小键盘+";
        case Keys.Subtract: return "小键盘-";
        case Keys.Decimal: return "小键盘.";
        case Keys.Divide: return "小键盘/";
        case Keys.OemSemicolon: return ";";
        case Keys.Oemplus: return "=";
        case Keys.Oemcomma: return ",";
        case Keys.OemMinus: return "-";
        case Keys.OemPeriod: return ".";
        case Keys.OemQuestion: return "/";
        case Keys.Oemtilde: return "`";
        case Keys.OemOpenBrackets: return "[";
        case Keys.OemPipe: return "\\";
        case Keys.OemCloseBrackets: return "]";
        case Keys.OemQuotes: return "'";
        case Keys.OemBackslash: return "\\";
        case Keys.VolumeMute: return "静音";
        case Keys.VolumeDown: return "音量-";
        case Keys.VolumeUp: return "音量+";
        case Keys.MediaNextTrack: return "下一曲";
        case Keys.MediaPreviousTrack: return "上一曲";
        case Keys.MediaStop: return "停止播放";
        case Keys.MediaPlayPause: return "播放/暂停";
        case Keys.BrowserBack: return "浏览器后退";
        case Keys.BrowserForward: return "浏览器前进";
        case Keys.BrowserRefresh: return "浏览器刷新";
        case Keys.BrowserHome: return "浏览器主页";
        case Keys.BrowserSearch: return "浏览器搜索";
        case Keys.BrowserFavorites: return "浏览器收藏";
        case Keys.LaunchMail: return "邮件";
        case Keys.SelectMedia: return "媒体";
        case Keys.LaunchApplication1: return "应用1";
        case Keys.LaunchApplication2: return "应用2";
        case Keys.Sleep: return "睡眠";
        default:
          return key.ToString();
      }
    }
  }
}
