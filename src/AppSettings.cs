using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace TsMouse
{
  /// <summary>用户设置，保存到 %AppData%\TSMOUSE\settings.ini。</summary>
  internal sealed class AppSettings
  {
    public TargetKind Target = TargetKind.MouseLeft;
    public int KeyCode = (int)Keys.A;
    public int IntervalMs = 50;
    public ActionMode Action = ActionMode.Click;
    public int HoldMs = 200;
    public bool RunOnce = false;
    public int DurationSec = 0;
    public int StartMods = 0;
    public int StartKey = (int)Keys.F6;
    public int StopMods = 0;
    public int StopKey = (int)Keys.F7;

    public static string SettingsDir
    {
      get
      {
        return Path.Combine(
          Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
          "TSMOUSE");
      }
    }

    public static string SettingsPath
    {
      get { return Path.Combine(SettingsDir, "settings.ini"); }
    }

    public static AppSettings Load()
    {
      AppSettings s = new AppSettings();
      try
      {
        if (File.Exists(SettingsPath))
        {
          string[] lines = File.ReadAllLines(SettingsPath, Encoding.UTF8);
          for (int i = 0; i < lines.Length; i++)
          {
            string line = lines[i].Trim();
            if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("#") || line.StartsWith("["))
              continue;
            int eq = line.IndexOf('=');
            if (eq <= 0) continue;
            string key = line.Substring(0, eq).Trim().ToLowerInvariant();
            string value = line.Substring(eq + 1).Trim();

            if (key == "target") s.Target = ParseEnum(value, s.Target);
            else if (key == "action") s.Action = ParseEnum(value, s.Action);
            else if (key == "key") s.KeyCode = ParseInt(value, s.KeyCode);
            else if (key == "interval") s.IntervalMs = ParseInt(value, s.IntervalMs);
            else if (key == "hold") s.HoldMs = ParseInt(value, s.HoldMs);
            else if (key == "runonce") s.RunOnce = value == "1" || string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
            else if (key == "duration") s.DurationSec = ParseInt(value, s.DurationSec);
            else if (key == "startmods") s.StartMods = ParseInt(value, s.StartMods);
            else if (key == "startkey") s.StartKey = ParseInt(value, s.StartKey);
            else if (key == "stopmods") s.StopMods = ParseInt(value, s.StopMods);
            else if (key == "stopkey") s.StopKey = ParseInt(value, s.StopKey);
          }
        }
      }
      catch
      {
        // 配置损坏时回落到默认值
      }
      s.Normalize();
      return s;
    }

    public void Save()
    {
      Directory.CreateDirectory(SettingsDir);
      List<string> lines = new List<string>();
      lines.Add("; TSMOUSE " + AppInfo.Version + " settings");
      lines.Add("target=" + Target);
      lines.Add("key=" + KeyCode);
      lines.Add("interval=" + IntervalMs);
      lines.Add("action=" + Action);
      lines.Add("hold=" + HoldMs);
      lines.Add("runonce=" + (RunOnce ? "1" : "0"));
      lines.Add("duration=" + DurationSec);
      lines.Add("startmods=" + StartMods);
      lines.Add("startkey=" + StartKey);
      lines.Add("stopmods=" + StopMods);
      lines.Add("stopkey=" + StopKey);
      File.WriteAllLines(SettingsPath, lines.ToArray(), new UTF8Encoding(false));
    }

    /// <summary>把配置限制在安全阈值内，并修复非法枚举/冲突热键。</summary>
    public void Normalize()
    {
      IntervalMs = Clamp(IntervalMs, ClickEngine.MIN_INTERVAL_MS, ClickEngine.MAX_INTERVAL_MS);
      HoldMs = Clamp(HoldMs, ClickEngine.MIN_HOLD_MS, ClickEngine.MAX_HOLD_MS);
      DurationSec = Clamp(DurationSec, 0, ClickEngine.MAX_DURATION_SEC);

      if (!Enum.IsDefined(typeof(TargetKind), Target)) Target = TargetKind.MouseLeft;
      if (!Enum.IsDefined(typeof(ActionMode), Action)) Action = ActionMode.Click;

      if (Target == TargetKind.Keyboard)
      {
        Keys k = (Keys)KeyCode;
        if (k == Keys.None || KeyNames.IsModifier(k)) KeyCode = (int)Keys.A;
      }

      Hotkey start = new Hotkey((HotkeyMods)StartMods, (Keys)StartKey);
      Hotkey stop = new Hotkey((HotkeyMods)StopMods, (Keys)StopKey);
      if (!KeyNames.IsValidGlobalHotkey(start)) { StartMods = 0; StartKey = (int)Keys.F6; }
      if (!KeyNames.IsValidGlobalHotkey(stop)) { StopMods = 0; StopKey = (int)Keys.F7; }

      start = new Hotkey((HotkeyMods)StartMods, (Keys)StartKey);
      stop = new Hotkey((HotkeyMods)StopMods, (Keys)StopKey);
      if (!start.IsEmpty && !stop.IsEmpty && start.Mods == stop.Mods && start.Key == stop.Key)
      {
        StopMods = 0;
        StopKey = start.Key == Keys.F7 ? (int)Keys.F6 : (int)Keys.F7;
      }
    }

    private static int ParseInt(string text, int fallback)
    {
      int v;
      return int.TryParse(text, out v) ? v : fallback;
    }

    private static T ParseEnum<T>(string text, T fallback) where T : struct
    {
      try
      {
        return (T)Enum.Parse(typeof(T), text, true);
      }
      catch
      {
        return fallback;
      }
    }

    private static int Clamp(int value, int min, int max)
    {
      if (value < min) return min;
      if (value > max) return max;
      return value;
    }
  }
}
