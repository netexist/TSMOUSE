using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace TsMouse
{
  /// <summary>连点目标类型。</summary>
  internal enum TargetKind
  {
    MouseLeft,
    MouseRight,
    MouseMiddle,
    MouseX1,
    MouseX2,
    Keyboard
  }

  /// <summary>动作形态。</summary>
  internal enum ActionMode
  {
    Click,        // 单击：按下 + 弹起
    DoubleClick,  // 双击：连续两次单击
    LongPress,    // 长按：按下保持一段时间再弹起
    HoldDown,     // 按住：按下后一直保持，停止时弹起
    ReleaseOnly   // 弹起：只发送弹起
  }

  internal enum StopReason
  {
    None,
    User,
    Completed,
    Error
  }

  /// <summary>一次连点任务的完整参数（启动时做快照，运行中改界面不影响本次任务）。</summary>
  internal sealed class ClickConfig
  {
    public TargetKind Target = TargetKind.MouseLeft;
    public int KeyCode = 0;
    public int IntervalMs = 50;
    public ActionMode Action = ActionMode.Click;
    public int HoldMs = 200;
    public bool RunOnce = false;
    public int DurationSec = 0;

    public ClickConfig Clone()
    {
      ClickConfig c = new ClickConfig();
      c.Target = Target;
      c.KeyCode = KeyCode;
      c.IntervalMs = IntervalMs;
      c.Action = Action;
      c.HoldMs = HoldMs;
      c.RunOnce = RunOnce;
      c.DurationSec = DurationSec;
      return c;
    }
  }

  /// <summary>
  /// 连点引擎：独立线程 + 1ms 系统定时精度，支持鼠标左/右/中/侧键与任意键盘键。
  /// 停止时一定会补发弹起，避免按键卡在按下状态。
  /// </summary>
  internal sealed class ClickEngine : IDisposable
  {
    public const int MIN_INTERVAL_MS = 1;
    public const int MAX_INTERVAL_MS = 60000;
    public const int MIN_HOLD_MS = 10;
    public const int MAX_HOLD_MS = 60000;
    public const int MAX_DURATION_SEC = 86400;

    private readonly ManualResetEvent _stopEvent = new ManualResetEvent(false);
    private readonly object _lifecycleLock = new object();

    private Thread _thread;
    private ClickConfig _config;
    private volatile bool _running;
    private int _downFlag;              // 1 = 目标当前处于按下状态
    private long _actions;
    private long _startTimestamp;
    private long _stopTimestamp;
    private volatile string _lastError;
    private volatile StopReason _reason = StopReason.None;

    public bool IsRunning { get { return _running; } }
    public string LastError { get { return _lastError; } }
    public StopReason Reason { get { return _reason; } }

    public long Actions
    {
      get { return Interlocked.Read(ref _actions); }
    }

    public TimeSpan Elapsed
    {
      get
      {
        long end = _running ? System.Diagnostics.Stopwatch.GetTimestamp() : _stopTimestamp;
        if (_startTimestamp == 0 || end <= _startTimestamp) return TimeSpan.Zero;
        return TimeSpan.FromSeconds((end - _startTimestamp) / (double)System.Diagnostics.Stopwatch.Frequency);
      }
    }

    public double Cps
    {
      get
      {
        double sec = Elapsed.TotalSeconds;
        if (sec < 0.001) return 0.0;
        return Actions / sec;
      }
    }

    /// <summary>启动连点；返回 false 时 LastError 给出原因。</summary>
    public bool Start(ClickConfig config)
    {
      lock (_lifecycleLock)
      {
        if (_running) return false;
        if (config == null) return false;
        if (config.Target == TargetKind.Keyboard && config.KeyCode <= 0)
        {
          _lastError = "请先设置键盘连点按键。";
          return false;
        }

        _config = config.Clone();
        _config.IntervalMs = Clamp(_config.IntervalMs, MIN_INTERVAL_MS, MAX_INTERVAL_MS);
        _config.HoldMs = Clamp(_config.HoldMs, MIN_HOLD_MS, MAX_HOLD_MS);
        _config.DurationSec = Clamp(_config.DurationSec, 0, MAX_DURATION_SEC);

        _lastError = null;
        _reason = StopReason.None;
        _actions = 0;
        _downFlag = 0;
        _startTimestamp = System.Diagnostics.Stopwatch.GetTimestamp();
        _stopTimestamp = 0;
        _stopEvent.Reset();
        _running = true;

        _thread = new Thread(EngineLoop);
        _thread.IsBackground = true;
        _thread.Priority = ThreadPriority.AboveNormal;
        _thread.Start();
        return true;
      }
    }

    /// <summary>停止连点并等待线程退出，随后确保目标已弹起。</summary>
    public void Stop()
    {
      lock (_lifecycleLock)
      {
        if (!_running && _thread == null) return;
        if (_running) _reason = StopReason.User;
        _running = false;
        _stopEvent.Set();

        Thread t = _thread;
        if (t != null && t != Thread.CurrentThread)
        {
          try { t.Join(1500); }
          catch { }
        }
        _thread = null;
        _stopTimestamp = System.Diagnostics.Stopwatch.GetTimestamp();
      }
      ReleaseTargetIfDown();
    }

    public void Dispose()
    {
      try { Stop(); }
      catch { }
      _stopEvent.Close();
    }

    private void EngineLoop()
    {
      Native.timeBeginPeriod(1);
      ClickConfig cfg = _config;
      Native.INPUT[] buffer = new Native.INPUT[1];

      try
      {
        long intervalTicks = MsToTicks(cfg.IntervalMs);
        long holdTicks = MsToTicks(cfg.HoldMs);
        long durationTicks = cfg.DurationSec > 0
          ? (long)(cfg.DurationSec * (double)System.Diagnostics.Stopwatch.Frequency)
          : 0;
        long start = _startTimestamp;
        long durationEnd = durationTicks > 0 ? start + durationTicks : 0;
        long next = start;
        bool firstCycle = true;

        while (_running)
        {
          // 按住模式：只按一次，随后等待停止或到达设定时长
          if (cfg.Action == ActionMode.HoldDown)
          {
            if (firstCycle)
            {
              PressDown(cfg, buffer);
              Interlocked.Increment(ref _actions);
              firstCycle = false;
            }
            if (durationEnd > 0 &&
                System.Diagnostics.Stopwatch.GetTimestamp() >= durationEnd)
            {
              _reason = StopReason.Completed;
              break;
            }
            int waitMs = 50;
            if (durationEnd > 0)
            {
              double remaining = (durationEnd - System.Diagnostics.Stopwatch.GetTimestamp()) * 1000.0
                                 / System.Diagnostics.Stopwatch.Frequency;
              if (remaining < waitMs) waitMs = Math.Max(1, (int)remaining);
            }
            if (_stopEvent.WaitOne(waitMs)) break;
            continue;
          }

          bool completed = DoOneCycle(cfg, buffer, holdTicks, durationEnd);
          if (!completed) break;

          if (cfg.RunOnce)
          {
            _reason = StopReason.Completed;
            break;
          }

          if (durationEnd > 0 &&
              System.Diagnostics.Stopwatch.GetTimestamp() >= durationEnd)
          {
            _reason = StopReason.Completed;
            break;
          }

          next += intervalTicks;
          long now = System.Diagnostics.Stopwatch.GetTimestamp();
          if (next < now) next = now;   // 动作耗时超过间隔时不做“补课爆发”，直接顺延

          // 等待间隙也不能越过持续时间终点，否则 1 秒任务会拖到 10 秒
          long wake = (durationEnd > 0 && durationEnd < next) ? durationEnd : next;
          if (!WaitUntil(wake)) break;
          if (durationEnd > 0 &&
              System.Diagnostics.Stopwatch.GetTimestamp() >= durationEnd)
          {
            _reason = StopReason.Completed;
            break;
          }
        }
      }
      catch (Exception ex)
      {
        if (_running || _reason != StopReason.User)
        {
          _lastError = ex.Message;
          _reason = StopReason.Error;
        }
      }
      finally
      {
        ReleaseTargetIfDown();
        _running = false;
        Native.timeEndPeriod(1);
        _stopTimestamp = System.Diagnostics.Stopwatch.GetTimestamp();
      }
    }

    /// <summary>执行一个动作周期；返回 false 表示被停止或到达持续时间。</summary>
    private bool DoOneCycle(ClickConfig cfg, Native.INPUT[] buffer, long holdTicks, long durationEnd)
    {
      switch (cfg.Action)
      {
        case ActionMode.DoubleClick:
          PressDown(cfg, buffer); PressUp(cfg, buffer);
          PressDown(cfg, buffer); PressUp(cfg, buffer);
          Interlocked.Increment(ref _actions);
          Interlocked.Increment(ref _actions);
          return true;

        case ActionMode.LongPress:
          PressDown(cfg, buffer);
          Interlocked.Increment(ref _actions);
          long now = System.Diagnostics.Stopwatch.GetTimestamp();
          long holdEnd = now + holdTicks;
          if (durationEnd > 0 && durationEnd < holdEnd) holdEnd = durationEnd;
          if (!WaitUntil(holdEnd))
          {
            PressUp(cfg, buffer);
            return false;
          }
          // 长按时长被“持续时间”截断：先松开，再结束任务
          bool reachedDuration = durationEnd > 0 &&
            System.Diagnostics.Stopwatch.GetTimestamp() >= durationEnd;
          PressUp(cfg, buffer);
          if (reachedDuration)
          {
            _reason = StopReason.Completed;
            return false;
          }
          return true;

        case ActionMode.ReleaseOnly:
          PressUp(cfg, buffer);
          Interlocked.Increment(ref _actions);
          return true;

        default: // Click
          PressDown(cfg, buffer); PressUp(cfg, buffer);
          Interlocked.Increment(ref _actions);
          return true;
      }
    }

    private void PressDown(ClickConfig cfg, Native.INPUT[] buffer)
    {
      Send(cfg, true, buffer);
      Interlocked.Exchange(ref _downFlag, 1);
    }

    private void PressUp(ClickConfig cfg, Native.INPUT[] buffer)
    {
      Send(cfg, false, buffer);
      Interlocked.Exchange(ref _downFlag, 0);
    }

    private void Send(ClickConfig cfg, bool down, Native.INPUT[] buffer)
    {
      bool ok;
      if (cfg.Target == TargetKind.Keyboard)
      {
        ok = Native.SendKey((uint)cfg.KeyCode, down, buffer);
      }
      else
      {
        ok = Native.SendMouse(MouseFlags(cfg.Target, down), MouseData(cfg.Target), buffer);
      }

      if (!ok)
      {
        int code = Marshal.GetLastWin32Error();
        throw new InvalidOperationException(
          "系统拒绝了模拟输入（错误码 " + code + "）。" +
          "如果目标程序以管理员权限运行，请右键选择“以管理员身份运行”本程序。");
      }
    }

    private static uint MouseFlags(TargetKind target, bool down)
    {
      switch (target)
      {
        case TargetKind.MouseRight: return down ? Native.MOUSEEVENTF_RIGHTDOWN : Native.MOUSEEVENTF_RIGHTUP;
        case TargetKind.MouseMiddle: return down ? Native.MOUSEEVENTF_MIDDLEDOWN : Native.MOUSEEVENTF_MIDDLEUP;
        case TargetKind.MouseX1:
        case TargetKind.MouseX2: return down ? Native.MOUSEEVENTF_XDOWN : Native.MOUSEEVENTF_XUP;
        default: return down ? Native.MOUSEEVENTF_LEFTDOWN : Native.MOUSEEVENTF_LEFTUP;
      }
    }

    private static uint MouseData(TargetKind target)
    {
      if (target == TargetKind.MouseX1) return Native.XBUTTON1;
      if (target == TargetKind.MouseX2) return Native.XBUTTON2;
      return 0;
    }

    /// <summary>停止时如果目标还处于按下状态，补发一次弹起。</summary>
    private void ReleaseTargetIfDown()
    {
      if (Interlocked.Exchange(ref _downFlag, 0) != 1) return;
      ClickConfig cfg = _config;
      if (cfg == null) return;
      try
      {
        Native.INPUT[] buffer = new Native.INPUT[1];
        Send(cfg, false, buffer);
      }
      catch
      {
        // 退出阶段失败也不能再抛异常
      }
    }

    private bool WaitUntil(long targetTicks)
    {
      while (_running)
      {
        long now = System.Diagnostics.Stopwatch.GetTimestamp();
        if (now >= targetTicks) return true;
        double remainMs = (targetTicks - now) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        if (remainMs > 2.0)
        {
          int sleep = (int)(remainMs - 1.0);
          if (sleep > 0 && _stopEvent.WaitOne(sleep)) return false;
        }
        else
        {
          Thread.SpinWait(400);
        }
      }
      return false;
    }

    private static long MsToTicks(int ms)
    {
      long ticks = (long)(ms * (double)System.Diagnostics.Stopwatch.Frequency / 1000.0);
      return ticks < 1 ? 1 : ticks;
    }

    private static int Clamp(int value, int min, int max)
    {
      if (value < min) return min;
      if (value > max) return max;
      return value;
    }
  }
}
