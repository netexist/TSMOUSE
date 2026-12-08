using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TsMouse
{
  /// <summary>TSMOUSE 主窗口：参数设置、状态展示、全局热键与连点引擎联动。</summary>
  internal sealed class MainForm : Form
  {
    private const int ID_HOTKEY_START = 0x5501;
    private const int ID_HOTKEY_STOP = 0x5502;

    private readonly ClickEngine _engine = new ClickEngine();
    private AppSettings _settings;
    private ClickConfig _runningConfig;

    private System.Windows.Forms.Timer _uiTimer;
    private System.Windows.Forms.Timer _saveTimer;
    private System.Windows.Forms.Timer _statusTimer;

    private FlatButton _btnMin;
    private FlatButton _btnClose;
    private FlatButton _btnStart;

    private ChipButton _chipLeft;
    private ChipButton _chipRight;
    private ChipButton _chipMiddle;
    private ChipButton _chipX1;
    private ChipButton _chipX2;
    private ChipButton _chipKeyboard;
    private ChipButton[] _actionChips;
    private ChipButton[] _runChips;
    private ChipButton[] _presetChips;
    private ChipButton _chipContinue;
    private ChipButton _chipOnce;

    private FlatSlider _sliderInterval;
    private NumberBox _numInterval;
    private NumberBox _numHold;
    private NumberBox _numDuration;

    private KeyCaptureBox _kbTarget;
    private KeyCaptureBox _hkStart;
    private KeyCaptureBox _hkStop;

    private StatePill _pill;
    private Label _lblCount;
    private Label _lblCps;
    private Label _lblElapsed;
    private Label _lblEstimate;
    private Label _lblActionDesc;
    private Label _lblHold;
    private Label _lblProgress;
    private Label _lblHotkeySummary;
    private ProgressTrack _progress;

    private bool _syncing;
    private bool _hotkeysSuspended;
    private bool _handleReady;
    private bool _closing;
    private bool _lastRunning;
    private bool _pulse;
    private int _pulseTick;

    private System.Windows.Forms.Timer _countdownTimer;
    private bool _countingDown;
    private int _countdownRemaining;
    private ClickConfig _pendingConfig;

    private string _statusText = "就绪";
    private Color _statusColor = Theme.Text2;
    private string _defaultStatus = "就绪";
    private Color _defaultColor = Theme.Text2;
    private string _hotkeyError;

    public MainForm()
    {
      _settings = AppSettings.Load();
      BuildBase();
      BuildHeader();
      BuildTargetCard();
      BuildParamsCard();
      BuildHotkeyCard();
      BuildStatusCard();
      BuildStartButton();
      BuildTipsCard();
      ApplySettingsToUi();
      InitTimers();
      _lastRunning = false;
    }

    protected override CreateParams CreateParams
    {
      get
      {
        CreateParams cp = base.CreateParams;
        cp.ClassStyle |= Native.CS_DROPSHADOW;
        return cp;
      }
    }

    private void BuildBase()
    {
      Text = AppInfo.WindowTitle;
      FormBorderStyle = FormBorderStyle.None;
      StartPosition = FormStartPosition.Manual;
      AutoScaleMode = AutoScaleMode.None;
      BackColor = Theme.Bg;
      ClientSize = new Size(Theme.S(940), Theme.S(720));
      MinimumSize = Size;
      MaximumSize = Size;
      DoubleBuffered = true;
      SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
               ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

      try
      {
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
      }
      catch
      {
        // 没有图标也不影响运行
      }

      Rectangle wa = Screen.PrimaryScreen.WorkingArea;
      Location = new Point(
        wa.Left + Math.Max(0, (wa.Width - Width) / 2),
        wa.Top + Math.Max(0, (wa.Height - Height) / 2));
      UpdateWindowRegion();
    }

    private void BuildHeader()
    {
      int size = Theme.S(32);
      int top = Theme.S(18);

      _btnClose = new FlatButton();
      _btnClose.Kind = ButtonKind.Ghost;
      _btnClose.Glyph = ButtonGlyph.Close;
      _btnClose.BackColor = Theme.Bg;
      _btnClose.Bounds = new Rectangle(ClientSize.Width - Theme.S(24) - size, top, size, size);
      _btnClose.Click += delegate { Close(); };
      Controls.Add(_btnClose);

      _btnMin = new FlatButton();
      _btnMin.Kind = ButtonKind.Ghost;
      _btnMin.Glyph = ButtonGlyph.Minimize;
      _btnMin.BackColor = Theme.Bg;
      _btnMin.Bounds = new Rectangle(_btnClose.Left - Theme.S(6) - size, top, size, size);
      _btnMin.Click += delegate { WindowState = FormWindowState.Minimized; };
      Controls.Add(_btnMin);
    }

    private void BuildTargetCard()
    {
      RoundedPanel card = AddCard(24, 84, 580, 156, "连点目标", "选择要自动执行的按键");
      int y = 52;
      int w = 102;
      int h = 34;
      int gap = 8;
      int x = 18;

      _chipLeft = AddChip(card, "鼠标左键", x, y, w, h, delegate { SelectTarget(TargetKind.MouseLeft); });
      x += w + gap;
      _chipRight = AddChip(card, "鼠标右键", x, y, w, h, delegate { SelectTarget(TargetKind.MouseRight); });
      x += w + gap;
      _chipMiddle = AddChip(card, "鼠标中键", x, y, w, h, delegate { SelectTarget(TargetKind.MouseMiddle); });
      x += w + gap;
      _chipX1 = AddChip(card, "侧键 1", x, y, w, h, delegate { SelectTarget(TargetKind.MouseX1); });
      x += w + gap;
      _chipX2 = AddChip(card, "侧键 2", x, y, w, h, delegate { SelectTarget(TargetKind.MouseX2); });

      _chipKeyboard = AddChip(card, "键盘按键", 18, 96, 102, 36, delegate { SelectTarget(TargetKind.Keyboard); });

      _kbTarget = new KeyCaptureBox();
      _kbTarget.Mode = CaptureMode.SingleKey;
      _kbTarget.BackColor = ContentBackColor(card);
      _kbTarget.Bounds = new Rectangle(Theme.S(128), Theme.S(96), Theme.S(200), Theme.S(36));
      _kbTarget.ComboChanged += OnTargetKeyChanged;
      _kbTarget.CaptureStateChanged += OnCaptureStateChanged;
      card.Controls.Add(_kbTarget);

      AddLabel(card, "点击右侧框，按下任意键", 12f, Theme.Text3, 340, 100, 220, 28,
        ContentAlignment.MiddleLeft, FontStyle.Regular);
    }

    private void BuildParamsCard()
    {
      RoundedPanel card = AddCard(24, 256, 580, 292, "连点参数", "间隔 1–60000 ms，越小越快");

      AddLabel(card, "点击间隔", 13.5f, Theme.Text2, 18, 54, 88, 28,
        ContentAlignment.MiddleLeft, FontStyle.Regular);

      _sliderInterval = new FlatSlider();
      _sliderInterval.Min = 1;
      _sliderInterval.Max = 1000;
      _sliderInterval.WheelStep = 5;
      _sliderInterval.BackColor = ContentBackColor(card);
      _sliderInterval.Bounds = new Rectangle(Theme.S(110), Theme.S(58), Theme.S(326), Theme.S(24));
      _sliderInterval.ValueChanged += delegate
      {
        if (!_syncing) ApplyInterval(_sliderInterval.Value);
      };
      card.Controls.Add(_sliderInterval);

      _numInterval = new NumberBox();
      _numInterval.Min = ClickEngine.MIN_INTERVAL_MS;
      _numInterval.Max = ClickEngine.MAX_INTERVAL_MS;
      _numInterval.Suffix = "ms";
      _numInterval.BackColor = ContentBackColor(card);
      _numInterval.Bounds = new Rectangle(Theme.S(444), Theme.S(48), Theme.S(100), Theme.S(36));
      _numInterval.ValueChanged += delegate
      {
        if (!_syncing) ApplyInterval(_numInterval.Value);
      };
      card.Controls.Add(_numInterval);

      AddLabel(card, "常用", 11.5f, Theme.Text3, 18, 94, 38, 24,
        ContentAlignment.MiddleLeft, FontStyle.Regular);

      _presetChips = new ChipButton[4];
      int[] presets = new int[] { 10, 50, 100, 500 };
      int px = 58;
      for (int i = 0; i < presets.Length; i++)
      {
        int value = presets[i];
        ChipButton chip = AddChip(card, value + " ms", px, 94, 62, 26,
          delegate { ApplyInterval(value); });
        _presetChips[i] = chip;
        px += 68;
      }

      _lblEstimate = AddLabel(card, "≈ 20 次/秒", 12f, Theme.Text3, 334, 94, 228, 26,
        ContentAlignment.MiddleRight, FontStyle.Regular);

      AddDivider(card, 18, 132, 544);

      AddLabel(card, "动作形态", 13.5f, Theme.Text2, 18, 144, 88, 32,
        ContentAlignment.MiddleLeft, FontStyle.Regular);

      string[] actionNames = new string[] { "单击", "双击", "长按", "按住", "弹起" };
      _actionChips = new ChipButton[5];
      for (int i = 0; i < actionNames.Length; i++)
      {
        int index = i;
        ChipButton chip = AddChip(card, actionNames[i], 110 + i * 90, 144, 86, 32,
          delegate { SelectAction((ActionMode)index); });
        _actionChips[i] = chip;
      }

      _lblActionDesc = AddLabel(card, "", 12f, Theme.Text3, 110, 184, 300, 20,
        ContentAlignment.MiddleLeft, FontStyle.Regular);

      _lblHold = AddLabel(card, "保持", 12f, Theme.Text3, 414, 184, 42, 20,
        ContentAlignment.MiddleLeft, FontStyle.Regular);
      _numHold = new NumberBox();
      _numHold.Min = ClickEngine.MIN_HOLD_MS;
      _numHold.Max = ClickEngine.MAX_HOLD_MS;
      _numHold.Suffix = "ms";
      _numHold.BackColor = ContentBackColor(card);
      _numHold.Bounds = new Rectangle(Theme.S(456), Theme.S(176), Theme.S(106), Theme.S(34));
      _numHold.ValueChanged += delegate
      {
        if (_syncing) return;
        _settings.HoldMs = _numHold.Value;
        UpdateIntervalEstimate();
        NotifyLiveChange();
        ScheduleSave();
      };
      card.Controls.Add(_numHold);

      AddDivider(card, 18, 220, 544);

      AddLabel(card, "运行方式", 13.5f, Theme.Text2, 18, 232, 88, 32,
        ContentAlignment.MiddleLeft, FontStyle.Regular);

      _chipContinue = AddChip(card, "连续连点", 110, 232, 108, 32,
        delegate { SelectRunOnce(false); });
      _chipOnce = AddChip(card, "单次执行", 224, 232, 108, 32,
        delegate { SelectRunOnce(true); });
      _runChips = new ChipButton[] { _chipContinue, _chipOnce };

      AddLabel(card, "持续时间", 12.5f, Theme.Text2, 340, 232, 66, 32,
        ContentAlignment.MiddleLeft, FontStyle.Regular);

      _numDuration = new NumberBox();
      _numDuration.Min = 0;
      _numDuration.Max = ClickEngine.MAX_DURATION_SEC;
      _numDuration.Suffix = "秒";
      _numDuration.BackColor = ContentBackColor(card);
      _numDuration.Bounds = new Rectangle(Theme.S(410), Theme.S(232), Theme.S(104), Theme.S(32));
      _numDuration.ValueChanged += delegate
      {
        if (_syncing) return;
        _settings.DurationSec = _numDuration.Value;
        UpdateProgressUi();
        NotifyLiveChange();
        ScheduleSave();
      };
      card.Controls.Add(_numDuration);

      AddLabel(card, "0=不限", 11.5f, Theme.Text3, 514, 232, 48, 32,
        ContentAlignment.MiddleLeft, FontStyle.Regular);
    }

    private void BuildHotkeyCard()
    {
      RoundedPanel card = AddCard(24, 564, 580, 108, "全局热键", "在任意界面生效");

      AddLabel(card, "开始", 13.5f, Theme.Text2, 18, 44, 44, 36,
        ContentAlignment.MiddleLeft, FontStyle.Regular);

      _hkStart = new KeyCaptureBox();
      _hkStart.Mode = CaptureMode.Hotkey;
      _hkStart.BackColor = ContentBackColor(card);
      _hkStart.Bounds = new Rectangle(Theme.S(64), Theme.S(44), Theme.S(150), Theme.S(36));
      _hkStart.CaptureStateChanged += OnCaptureStateChanged;
      _hkStart.ComboChanged += delegate
      {
        if (!_syncing) TryChangeHotkey(true, _hkStart.Combo);
      };
      card.Controls.Add(_hkStart);

      AddLabel(card, "停止", 13.5f, Theme.Text2, 234, 44, 44, 36,
        ContentAlignment.MiddleLeft, FontStyle.Regular);

      _hkStop = new KeyCaptureBox();
      _hkStop.Mode = CaptureMode.Hotkey;
      _hkStop.BackColor = ContentBackColor(card);
      _hkStop.Bounds = new Rectangle(Theme.S(280), Theme.S(44), Theme.S(150), Theme.S(36));
      _hkStop.CaptureStateChanged += OnCaptureStateChanged;
      _hkStop.ComboChanged += delegate
      {
        if (!_syncing) TryChangeHotkey(false, _hkStop.Combo);
      };
      card.Controls.Add(_hkStop);

      AddLabel(card, "快捷键需包含 Ctrl / Alt / Shift，或使用 F1–F24；右键可清除", 11.5f, Theme.Text3,
        18, 82, 544, 18, ContentAlignment.MiddleLeft, FontStyle.Regular);
    }

    private void BuildStatusCard()
    {
      RoundedPanel card = new RoundedPanel();
      card.Bounds = new Rectangle(Theme.S(620), Theme.S(84), Theme.S(296), Theme.S(250));
      card.Radius = 14;
      card.Fill = Theme.Panel;
      card.BorderColor = Theme.Line;
      card.BackColor = Theme.Bg;
      Controls.Add(card);

      _pill = new StatePill();
      _pill.Caption = "待机";
      _pill.Bounds = new Rectangle(Theme.S(18), Theme.S(16), Theme.S(88), Theme.S(24));
      _pill.BackColor = ContentBackColor(card);
      card.Controls.Add(_pill);

      _lblCount = AddLabel(card, "0", 44f, Theme.Text, 18, 44, 260, 60,
        ContentAlignment.MiddleLeft, FontStyle.Bold);
      AddLabel(card, "累计执行", 12f, Theme.Text3, 18, 104, 200, 18,
        ContentAlignment.MiddleLeft, FontStyle.Regular);

      AddLabel(card, "速度", 11.5f, Theme.Text3, 18, 136, 110, 18,
        ContentAlignment.MiddleLeft, FontStyle.Regular);
      _lblCps = AddLabel(card, "0.0 次/秒", 16f, Theme.Text, 18, 154, 130, 24,
        ContentAlignment.MiddleLeft, FontStyle.Bold);

      AddLabel(card, "用时", 11.5f, Theme.Text3, 150, 136, 110, 18,
        ContentAlignment.MiddleLeft, FontStyle.Regular);
      _lblElapsed = AddLabel(card, "00:00", 16f, Theme.Text, 150, 154, 120, 24,
        ContentAlignment.MiddleLeft, FontStyle.Bold);

      _progress = new ProgressTrack();
      _progress.BackColor = ContentBackColor(card);
      _progress.Bounds = new Rectangle(Theme.S(18), Theme.S(196), Theme.S(260), Theme.S(6));
      card.Controls.Add(_progress);

      _lblProgress = AddLabel(card, "不限时长，直到手动停止", 11.5f, Theme.Text3, 18, 208, 260, 18,
        ContentAlignment.MiddleLeft, FontStyle.Regular);
    }

    private void BuildStartButton()
    {
      _btnStart = new FlatButton();
      _btnStart.Kind = ButtonKind.Primary;
      _btnStart.Font = Theme.Font(16f, FontStyle.Bold);
      _btnStart.BackColor = Theme.Bg;
      _btnStart.Bounds = new Rectangle(Theme.S(620), Theme.S(350), Theme.S(296), Theme.S(56));
      _btnStart.Click += delegate { ToggleRun(); };
      Controls.Add(_btnStart);
    }

    private void BuildTipsCard()
    {
      RoundedPanel card = AddCard(620, 422, 296, 250, "使用提示", null);

      AddLabel(card, "①  把鼠标移到需要连点的位置", 12.5f, Theme.Text2, 18, 42, 260, 22,
        ContentAlignment.MiddleLeft, FontStyle.Regular);
      AddLabel(card, "②  按开始热键启动，按停止热键结束", 12.5f, Theme.Text2, 18, 68, 260, 22,
        ContentAlignment.MiddleLeft, FontStyle.Regular);
      AddLabel(card, "③  关闭窗口会自动松开按下的键", 12.5f, Theme.Text2, 18, 94, 260, 22,
        ContentAlignment.MiddleLeft, FontStyle.Regular);
      AddLabel(card, "④  目标窗口若以管理员权限运行，请以管理员身份运行本程序",
        11.5f, Theme.Text3, 18, 118, 260, 44, ContentAlignment.MiddleLeft, FontStyle.Regular);

      RoundedPanel summary = new RoundedPanel();
      summary.Fill = Theme.Panel2;
      summary.BorderColor = Theme.Line;
      summary.Radius = 10;
      summary.BackColor = Theme.Panel;
      summary.Bounds = new Rectangle(Theme.S(18), Theme.S(174), Theme.S(260), Theme.S(58));
      card.Controls.Add(summary);

      AddLabel(summary, "当前快捷键", 11f, Theme.Text3, 12, 6, 236, 16,
        ContentAlignment.MiddleLeft, FontStyle.Regular);
      _lblHotkeySummary = AddLabel(summary, "F6 开始 · F7 停止", 12.5f, Theme.Brand, 12, 24, 236, 24,
        ContentAlignment.MiddleLeft, FontStyle.Bold);
      _lblHotkeySummary.AutoEllipsis = true;
    }

    private void ApplySettingsToUi()
    {
      _syncing = true;
      _sliderInterval.Value = Math.Min(_sliderInterval.Max, _settings.IntervalMs);
      _numInterval.Value = _settings.IntervalMs;
      _numHold.Value = _settings.HoldMs;
      _numDuration.Value = _settings.DurationSec;
      _kbTarget.SetCombo(new Hotkey(HotkeyMods.None, (Keys)_settings.KeyCode));
      _hkStart.SetCombo(new Hotkey((HotkeyMods)_settings.StartMods, (Keys)_settings.StartKey));
      _hkStop.SetCombo(new Hotkey((HotkeyMods)_settings.StopMods, (Keys)_settings.StopKey));
      _syncing = false;

      UpdateTargetUi();
      UpdateActionUi();
      UpdateHotkeyUi();
      UpdateStatsUi();
    }

    private void InitTimers()
    {
      _uiTimer = new System.Windows.Forms.Timer();
      _uiTimer.Interval = 50;
      _uiTimer.Tick += OnUiTick;
      _uiTimer.Start();

      _saveTimer = new System.Windows.Forms.Timer();
      _saveTimer.Interval = 700;
      _saveTimer.Tick += delegate
      {
        _saveTimer.Stop();
        SaveSettingsNow();
      };

      _statusTimer = new System.Windows.Forms.Timer();
      _statusTimer.Interval = 3500;
      _statusTimer.Tick += delegate
      {
        _statusTimer.Stop();
        _statusText = _defaultStatus;
        _statusColor = _defaultColor;
        InvalidateFooter();
      };

      _countdownTimer = new System.Windows.Forms.Timer();
      _countdownTimer.Interval = 1000;
      _countdownTimer.Tick += OnCountdownTick;
    }

    private void OnUiTick(object sender, EventArgs e)
    {
      if (_closing || IsDisposed) return;
      bool running = _engine.IsRunning;
      UpdateStatsUi();

      if (running)
      {
        _pulseTick++;
        if (_pulseTick >= 10)
        {
          _pulseTick = 0;
          _pulse = !_pulse;
          _pill.Pulse = _pulse;
          _pill.Invalidate();
        }
      }

      if (running != _lastRunning)
      {
        ApplyRunningUi(running);
        if (!running) ShowStopStatus();
      }
    }

    private void ToggleRun()
    {
      if (_countingDown)
      {
        CancelCountdown();
        return;
      }
      if (_engine.IsRunning) StopRun();
      else StartRun(true);
    }

    private void StartRun(bool withCountdown)
    {
      if (_engine.IsRunning || _countingDown) return;
      CommitEditors();
      SaveSettingsNow();

      string error = ValidateBeforeStart();
      if (error != null)
      {
        SetStatus(error, Theme.Warn, true);
        return;
      }

      ClickConfig cfg = BuildConfig();
      if (withCountdown)
      {
        BeginCountdown(cfg);
        return;
      }
      TryStartNow(cfg);
    }

    /// <summary>
    /// 按钮启动：先进入 3 秒准备倒计时，按钮立即变成红色“停止连点”。
    /// 这样用户有时间把鼠标从按钮移到目标位置，避免第一下模拟点击点回按钮。
    /// </summary>
    private void BeginCountdown(ClickConfig cfg)
    {
      _pendingConfig = cfg;
      _countingDown = true;
      _countdownRemaining = 3;
      ResetStatsUi();

      _pill.Active = false;
      _pill.Pulse = false;
      _pill.Caption = "准备中";
      _pill.Invalidate();
      _btnStart.Kind = ButtonKind.Danger;
      _btnStart.Invalidate();

      if (_statusTimer != null) _statusTimer.Stop();
      UpdateCountdownUi();

      if (_countdownTimer != null)
      {
        _countdownTimer.Stop();
        _countdownTimer.Start();
      }
    }

    private void OnCountdownTick(object sender, EventArgs e)
    {
      if (!_countingDown || _closing) return;

      _countdownRemaining--;
      if (_countdownRemaining > 0)
      {
        UpdateCountdownUi();
        return;
      }

      _countdownTimer.Stop();
      _countingDown = false;
      ClickConfig cfg = _pendingConfig;
      _pendingConfig = null;
      TryStartNow(cfg);
    }

    private void UpdateCountdownUi()
    {
      _btnStart.Text = "停止连点 · " + _countdownRemaining + "s";
      _btnStart.Invalidate();
      _pill.Caption = "准备中";
      _pill.Active = false;
      _pill.Invalidate();
      _lblProgress.Text = _countdownRemaining + " 秒后开始…";
      _statusText = _countdownRemaining + " 秒后开始，请把鼠标移到目标位置";
      _statusColor = Theme.Warn;
      InvalidateFooter();
    }

    private void CancelCountdown()
    {
      if (!_countingDown) return;
      _countingDown = false;
      _pendingConfig = null;
      if (_countdownTimer != null) _countdownTimer.Stop();
      ShowIdleUi();
      SetStatus("已取消启动", Theme.Text2, true);
    }

    /// <summary>倒计时结束前检查鼠标是否仍压在本程序窗口上，避免自点回环。</summary>
    private bool IsCursorOverThisApp()
    {
      Native.POINT point;
      point.X = Cursor.Position.X;
      point.Y = Cursor.Position.Y;
      IntPtr hwnd = Native.WindowFromPoint(point);
      if (hwnd == IntPtr.Zero) return false;
      return Native.GetAncestor(hwnd, Native.GA_ROOT) == Handle;
    }

    private void TryStartNow(ClickConfig cfg)
    {
      if (cfg == null) return;

      if (cfg.Target != TargetKind.Keyboard && IsCursorOverThisApp())
      {
        _countingDown = false;
        _pendingConfig = null;
        if (_countdownTimer != null) _countdownTimer.Stop();
        ShowIdleUi();
        SetStatus("鼠标还停在 TSMOUSE 窗口上，请先移到目标位置再开始。", Theme.Warn, true);
        return;
      }

      ResetStatsUi();
      if (!_engine.Start(cfg))
      {
        ShowIdleUi();
        SetStatus(_engine.LastError, Theme.Danger, true);
        return;
      }

      _runningConfig = cfg;
      ApplyRunningUi(true);
      if (cfg.IntervalMs <= 3)
        SetStatus("连点已开始 · 极速模式，CPU 占用较高", Theme.Warn, true);
      else
        SetStatus("连点已开始 · 按停止热键结束", Theme.Brand, true);
    }

    private void ShowIdleUi()
    {
      _lastRunning = false;
      ResetStatsUi();
      _pill.Active = false;
      _pill.Pulse = false;
      _pill.Caption = "待机";
      _pill.Invalidate();
      _btnStart.Kind = ButtonKind.Primary;
      _btnStart.Invalidate();
      UpdateStartButtonText();
      UpdateProgressUi();
    }

    private void StopRun()
    {
      if (!_engine.IsRunning) return;
      _engine.Stop();
      ApplyRunningUi(false);
      UpdateStatsUi();
      ShowStopStatus();
    }

    private void ShowStopStatus()
    {
      long actions = _engine.Actions;
      if (_engine.Reason == StopReason.Error)
      {
        SetStatus("已停止 · " + _engine.LastError, Theme.Danger, true);
      }
      else if (_engine.Reason == StopReason.Completed)
      {
        SetStatus("已完成 · 累计执行 " + actions.ToString("N0") + " 次", Theme.Brand, true);
      }
      else
      {
        SetStatus("已停止 · 累计执行 " + actions.ToString("N0") + " 次", Theme.Text2, true);
      }
    }

    private string ValidateBeforeStart()
    {
      if (_settings.IntervalMs < ClickEngine.MIN_INTERVAL_MS ||
          _settings.IntervalMs > ClickEngine.MAX_INTERVAL_MS)
        return "点击间隔必须在 " + ClickEngine.MIN_INTERVAL_MS + "–" +
               ClickEngine.MAX_INTERVAL_MS + " ms 之间。";

      if (_settings.HoldMs < ClickEngine.MIN_HOLD_MS ||
          _settings.HoldMs > ClickEngine.MAX_HOLD_MS)
        return "长按保持时间必须在 " + ClickEngine.MIN_HOLD_MS + "–" +
               ClickEngine.MAX_HOLD_MS + " ms 之间。";

      if (_settings.Target == TargetKind.Keyboard)
      {
        Keys key = (Keys)_settings.KeyCode;
        if (key == Keys.None || KeyNames.IsModifier(key))
          return "请先设置键盘连点按键。";

        Hotkey start = CurrentStartHotkey();
        Hotkey stop = CurrentStopHotkey();
        if (!start.IsEmpty && start.Mods == HotkeyMods.None && start.Key == key)
          return "连点目标不能与开始热键相同。";
        if (!stop.IsEmpty && stop.Mods == HotkeyMods.None && stop.Key == key)
          return "连点目标不能与停止热键相同。";
      }

      return null;
    }

    private ClickConfig BuildConfig()
    {
      ClickConfig c = new ClickConfig();
      c.Target = _settings.Target;
      c.KeyCode = _settings.KeyCode;
      c.IntervalMs = _settings.IntervalMs;
      c.Action = _settings.Action;
      c.HoldMs = _settings.HoldMs;
      c.RunOnce = _settings.RunOnce;
      c.DurationSec = _settings.DurationSec;
      return c;
    }

    private void ApplyRunningUi(bool running)
    {
      _lastRunning = running;
      _pill.Active = running;
      _pill.Pulse = false;
      _pulse = false;

      if (running)
      {
        _pill.Caption = "运行中";
      }
      else if (_engine.Reason == StopReason.Completed)
      {
        _pill.Caption = "已完成";
      }
      else if (_engine.Reason == StopReason.Error)
      {
        _pill.Caption = "已停止";
      }
      else
      {
        _pill.Caption = "待机";
      }
      _pill.Invalidate();

      _btnStart.Kind = running ? ButtonKind.Danger : ButtonKind.Primary;
      _btnStart.Invalidate();
      UpdateStartButtonText();
      UpdateProgressUi();
    }

    private void UpdateStartButtonText()
    {
      if (_countingDown)
      {
        _btnStart.Text = "停止连点 · " + _countdownRemaining + "s";
        return;
      }

      Hotkey start = CurrentStartHotkey();
      Hotkey stop = CurrentStopHotkey();
      string suffix;
      if (_engine.IsRunning)
        suffix = stop.IsEmpty ? "" : "   " + KeyNames.HotkeyText(stop);
      else
        suffix = start.IsEmpty ? "" : "   " + KeyNames.HotkeyText(start);
      _btnStart.Text = (_engine.IsRunning ? "停止连点" : "开始连点") + suffix;
    }

    private void ResetStatsUi()
    {
      _lblCount.Text = "0";
      _lblCps.Text = "0.0 次/秒";
      _lblElapsed.Text = "00:00";
      _progress.Value = 0;
      _lblProgress.Text = "准备开始…";
    }

    private void UpdateStatsUi()
    {
      _lblCount.Text = _engine.Actions.ToString("N0");
      _lblCps.Text = _engine.Cps.ToString("0.0") + " 次/秒";
      _lblElapsed.Text = FormatClock(_engine.Elapsed);
      UpdateProgressUi();
    }

    private void UpdateProgressUi()
    {
      if (_countingDown)
      {
        _progress.Visible = false;
        _progress.Value = 0;
        _lblProgress.Text = _countdownRemaining + " 秒后开始…";
        return;
      }

      int duration = _engine.IsRunning && _runningConfig != null
        ? _runningConfig.DurationSec
        : _settings.DurationSec;

      if (duration <= 0)
      {
        _progress.Visible = false;
        _progress.Value = 0;
        bool singleCompleted = _engine.Reason == StopReason.Completed && !_engine.IsRunning &&
                               _runningConfig != null && _runningConfig.RunOnce;
        if (singleCompleted)
          _lblProgress.Text = "单次执行已完成";
        else if (_engine.IsRunning &&
            ((_runningConfig != null && _runningConfig.Action == ActionMode.HoldDown) ||
             (_runningConfig == null && _settings.Action == ActionMode.HoldDown)))
          _lblProgress.Text = "按住中 · 按停止热键松开";
        else if (_engine.IsRunning)
          _lblProgress.Text = "不限时长 · 按停止热键结束";
        else
          _lblProgress.Text = "不限时长，直到手动停止";
        return;
      }

      _progress.Visible = true;
      double total = duration;
      double seconds = _engine.Elapsed.TotalSeconds;
      _progress.Value = total <= 0 ? 0 : Math.Min(1.0, seconds / total);

      if (_engine.Reason == StopReason.Completed && !_engine.IsRunning)
      {
        _lblProgress.Text = "已完成 · 达到设定时长";
      }
      else if (_engine.IsRunning)
      {
        _lblProgress.Text = "已用 " + FormatClock(TimeSpan.FromSeconds(seconds)) +
                            " / 共 " + FormatClock(TimeSpan.FromSeconds(total));
      }
      else
      {
        _lblProgress.Text = "共 " + FormatClock(TimeSpan.FromSeconds(total)) + " · 到点自动停止";
      }
    }

    private static string FormatClock(TimeSpan time)
    {
      if (time.TotalHours >= 1)
      {
        return string.Format("{0}:{1:00}:{2:00}",
          (int)time.TotalHours, time.Minutes, time.Seconds);
      }
      return string.Format("{0:00}:{1:00}", (int)time.TotalMinutes, time.Seconds);
    }

    private void SelectTarget(TargetKind target)
    {
      _settings.Target = target;
      UpdateTargetUi();
      ScheduleSave();
      NotifyLiveChange();
    }

    private void UpdateTargetUi()
    {
      _chipLeft.Checked = _settings.Target == TargetKind.MouseLeft;
      _chipRight.Checked = _settings.Target == TargetKind.MouseRight;
      _chipMiddle.Checked = _settings.Target == TargetKind.MouseMiddle;
      _chipX1.Checked = _settings.Target == TargetKind.MouseX1;
      _chipX2.Checked = _settings.Target == TargetKind.MouseX2;
      _chipKeyboard.Checked = _settings.Target == TargetKind.Keyboard;
      _kbTarget.SetCombo(new Hotkey(HotkeyMods.None, (Keys)_settings.KeyCode));
    }

    private void OnTargetKeyChanged(object sender, EventArgs e)
    {
      if (_syncing) return;

      Keys key = _kbTarget.Combo.Key;
      if (key == Keys.None || KeyNames.IsModifier(key))
      {
        RevertTargetBox();
        SetStatus("键盘连点目标不能为空。", Theme.Warn, true);
        return;
      }

      Hotkey start = CurrentStartHotkey();
      Hotkey stop = CurrentStopHotkey();
      if (!start.IsEmpty && start.Mods == HotkeyMods.None && start.Key == key)
      {
        RevertTargetBox();
        SetStatus("该按键已被开始热键占用，请换一个。", Theme.Warn, true);
        return;
      }
      if (!stop.IsEmpty && stop.Mods == HotkeyMods.None && stop.Key == key)
      {
        RevertTargetBox();
        SetStatus("该按键已被停止热键占用，请换一个。", Theme.Warn, true);
        return;
      }

      _settings.KeyCode = (int)key;
      _settings.Target = TargetKind.Keyboard;
      UpdateTargetUi();
      ScheduleSave();
      NotifyLiveChange();
      SetStatus("连点目标已设为 " + KeyNames.ToText(key), Theme.Text2, true);
    }

    private void RevertTargetBox()
    {
      _kbTarget.SetCombo(new Hotkey(HotkeyMods.None, (Keys)_settings.KeyCode));
    }

    private void SelectAction(ActionMode action)
    {
      _settings.Action = action;
      UpdateActionUi();
      ScheduleSave();
      NotifyLiveChange();
    }

    private void SelectRunOnce(bool runOnce)
    {
      _settings.RunOnce = runOnce;
      UpdateActionUi();
      ScheduleSave();
      NotifyLiveChange();
    }

    private void ApplyInterval(int value)
    {
      value = Math.Max(ClickEngine.MIN_INTERVAL_MS, Math.Min(ClickEngine.MAX_INTERVAL_MS, value));
      _settings.IntervalMs = value;

      _syncing = true;
      _sliderInterval.Value = Math.Min(_sliderInterval.Max, value);
      _numInterval.Value = value;
      _syncing = false;

      UpdateIntervalEstimate();
      ScheduleSave();
      NotifyLiveChange();
    }

    private void UpdateActionUi()
    {
      _actionChips[0].Checked = _settings.Action == ActionMode.Click;
      _actionChips[1].Checked = _settings.Action == ActionMode.DoubleClick;
      _actionChips[2].Checked = _settings.Action == ActionMode.LongPress;
      _actionChips[3].Checked = _settings.Action == ActionMode.HoldDown;
      _actionChips[4].Checked = _settings.Action == ActionMode.ReleaseOnly;

      _chipContinue.Checked = !_settings.RunOnce;
      _chipOnce.Checked = _settings.RunOnce;

      switch (_settings.Action)
      {
        case ActionMode.DoubleClick:
          _lblActionDesc.Text = "每次连续点击两下，适合双击场景";
          break;
        case ActionMode.LongPress:
          _lblActionDesc.Text = "按下后保持指定时长，再自动弹起";
          break;
        case ActionMode.HoldDown:
          _lblActionDesc.Text = "按下后一直保持，停止时自动弹起";
          break;
        case ActionMode.ReleaseOnly:
          _lblActionDesc.Text = "只发送弹起动作，不会按下";
          break;
        default:
          _lblActionDesc.Text = "每次按下并弹起，模拟一次完整点击";
          break;
      }

      bool longPress = _settings.Action == ActionMode.LongPress;
      _lblHold.Visible = longPress;
      _numHold.Visible = longPress;
      _numHold.Enabled = longPress;

      bool holdDown = _settings.Action == ActionMode.HoldDown;
      bool useInterval = !holdDown && !_settings.RunOnce;
      _sliderInterval.Enabled = useInterval;
      _numInterval.Enabled = useInterval;
      for (int i = 0; i < _presetChips.Length; i++) _presetChips[i].Enabled = useInterval;

      _chipContinue.Enabled = !holdDown;
      _chipOnce.Enabled = !holdDown;
      _numDuration.Enabled = !_settings.RunOnce;

      UpdateIntervalEstimate();
      UpdateProgressUi();
    }

    private void UpdateIntervalEstimate()
    {
      if (_settings.RunOnce)
      {
        _lblEstimate.Text = "单次执行";
        _lblEstimate.ForeColor = Theme.Text3;
        return;
      }

      if (_settings.Action == ActionMode.HoldDown)
      {
        _lblEstimate.Text = "持续按住";
        _lblEstimate.ForeColor = Theme.Text3;
        return;
      }

      double interval = Math.Max(1, _settings.IntervalMs);
      double cps;
      if (_settings.Action == ActionMode.LongPress)
        cps = 1000.0 / (interval + Math.Max(1, _settings.HoldMs));
      else if (_settings.Action == ActionMode.DoubleClick)
        cps = 2000.0 / interval;
      else
        cps = 1000.0 / interval;

      _lblEstimate.Text = "≈ " + (cps >= 1 ? cps.ToString("0.#") : cps.ToString("0.##")) + " 次/秒";
      _lblEstimate.ForeColor = _settings.IntervalMs < 10 ? Theme.Warn : Theme.Text3;
    }

    private void UpdateHotkeyUi()
    {
      _syncing = true;
      _hkStart.SetCombo(CurrentStartHotkey());
      _hkStop.SetCombo(CurrentStopHotkey());
      _syncing = false;

      Hotkey start = CurrentStartHotkey();
      Hotkey stop = CurrentStopHotkey();
      string startText = start.IsEmpty ? "未设置" : KeyNames.HotkeyText(start);
      string stopText = stop.IsEmpty ? "未设置" : KeyNames.HotkeyText(stop);
      _lblHotkeySummary.Text = startText + " 开始  ·  " + stopText + " 停止";
      UpdateStartButtonText();
    }

    private void TryChangeHotkey(bool isStart, Hotkey hotkey)
    {
      string error = null;
      if (!KeyNames.IsValidGlobalHotkey(hotkey))
        error = "全局热键需包含 Ctrl / Alt / Shift，或使用 F1–F24。";

      Hotkey start = isStart ? hotkey : CurrentStartHotkey();
      Hotkey stop = isStart ? CurrentStopHotkey() : hotkey;

      if (error == null && !start.IsEmpty && !stop.IsEmpty &&
          start.Mods == stop.Mods && start.Key == stop.Key)
        error = "开始热键和停止热键不能相同。";

      if (error == null && _settings.Target == TargetKind.Keyboard)
      {
        Keys key = (Keys)_settings.KeyCode;
        if (!start.IsEmpty && start.Mods == HotkeyMods.None && start.Key == key)
          error = "开始热键不能与连点目标按键相同。";
        if (!stop.IsEmpty && stop.Mods == HotkeyMods.None && stop.Key == key)
          error = "停止热键不能与连点目标按键相同。";
      }

      if (error != null)
      {
        RevertHotkeyBox(isStart);
        SetStatus(error, Theme.Warn, true);
        return;
      }

      int oldStartMods = _settings.StartMods;
      int oldStartKey = _settings.StartKey;
      int oldStopMods = _settings.StopMods;
      int oldStopKey = _settings.StopKey;

      _settings.StartMods = (int)start.Mods;
      _settings.StartKey = (int)start.Key;
      _settings.StopMods = (int)stop.Mods;
      _settings.StopKey = (int)stop.Key;

      string registerError = RegisterHotkeys();
      if (registerError != null)
      {
        _settings.StartMods = oldStartMods;
        _settings.StartKey = oldStartKey;
        _settings.StopMods = oldStopMods;
        _settings.StopKey = oldStopKey;
        RevertHotkeyBox(isStart);
        ApplyHotkeys();
        SetStatus("该快捷键已被其他程序占用，请换一个。", Theme.Warn, true);
        return;
      }

      UpdateHotkeyUi();
      UpdateDefaultStatus();
      _statusTimer.Stop();
      _statusText = "快捷键已更新";
      _statusColor = Theme.Brand;
      InvalidateFooter();
      _statusTimer.Start();
      ScheduleSave();
    }

    private void RevertHotkeyBox(bool isStart)
    {
      _syncing = true;
      if (isStart) _hkStart.SetCombo(CurrentStartHotkey());
      else _hkStop.SetCombo(CurrentStopHotkey());
      _syncing = false;
    }

    private Hotkey CurrentStartHotkey()
    {
      return new Hotkey((HotkeyMods)_settings.StartMods, (Keys)_settings.StartKey);
    }

    private Hotkey CurrentStopHotkey()
    {
      return new Hotkey((HotkeyMods)_settings.StopMods, (Keys)_settings.StopKey);
    }

    private void OnCaptureStateChanged(object sender, EventArgs e)
    {
      KeyCaptureBox box = sender as KeyCaptureBox;
      if (box == null) return;

      if (box.IsCapturing)
      {
        if (_countingDown) CancelCountdown();
        if (_engine.IsRunning) StopRun();
        SuspendHotkeys();
      }
      else
      {
        ResumeHotkeys();
      }
    }

    private void SuspendHotkeys()
    {
      if (_hotkeysSuspended) return;
      _hotkeysSuspended = true;
      UnregisterHotkeys();
      _statusTimer.Stop();
      _statusText = "正在设置快捷键…";
      _statusColor = Theme.Warn;
      InvalidateFooter();
    }

    private void ResumeHotkeys()
    {
      if (!_hotkeysSuspended) return;
      _hotkeysSuspended = false;
      ApplyHotkeys();
    }

    private void ApplyHotkeys()
    {
      if (!_handleReady || _closing || _hotkeysSuspended) return;
      string error = RegisterHotkeys();
      UpdateDefaultStatus();
      if (_statusTimer != null) _statusTimer.Stop();
      _statusText = error == null ? _defaultStatus : ("热键注册失败 · " + _hotkeyError);
      _statusColor = error == null ? _defaultColor : Theme.Warn;
      InvalidateFooter();
    }

    private string RegisterHotkeys()
    {
      UnregisterHotkeys();
      _hotkeyError = null;
      if (!_handleReady || _closing) return null;

      Hotkey start = CurrentStartHotkey();
      Hotkey stop = CurrentStopHotkey();
      string error = null;

      if (!start.IsEmpty &&
          !Native.RegisterHotKey(Handle, ID_HOTKEY_START,
            (uint)start.Mods | Native.MOD_NOREPEAT, (uint)start.Key))
      {
        error = "开始热键 " + KeyNames.HotkeyText(start) + " 注册失败（可能被其他程序占用）";
      }

      if (!stop.IsEmpty &&
          !Native.RegisterHotKey(Handle, ID_HOTKEY_STOP,
            (uint)stop.Mods | Native.MOD_NOREPEAT, (uint)stop.Key))
      {
        if (error != null) error += "；";
        error += "停止热键 " + KeyNames.HotkeyText(stop) + " 注册失败（可能被其他程序占用）";
      }

      _hotkeyError = error;
      return error;
    }

    private void UnregisterHotkeys()
    {
      if (!_handleReady) return;
      Native.UnregisterHotKey(Handle, ID_HOTKEY_START);
      Native.UnregisterHotKey(Handle, ID_HOTKEY_STOP);
    }

    private void UpdateDefaultStatus()
    {
      Hotkey start = CurrentStartHotkey();
      Hotkey stop = CurrentStopHotkey();

      if (!string.IsNullOrEmpty(_hotkeyError))
      {
        _defaultStatus = "热键异常 · 请更换被占用的快捷键";
        _defaultColor = Theme.Warn;
      }
      else if (start.IsEmpty && stop.IsEmpty)
      {
        _defaultStatus = "就绪 · 未设置全局热键";
        _defaultColor = Theme.Text2;
      }
      else
      {
        _defaultStatus = "就绪 · 全局热键已生效";
        _defaultColor = Theme.Text2;
      }

      if (_statusTimer == null || !_statusTimer.Enabled)
      {
        _statusText = _defaultStatus;
        _statusColor = _defaultColor;
      }
      InvalidateFooter();
    }

    private void SetStatus(string text, Color color, bool temporary)
    {
      _statusText = text;
      _statusColor = color;
      InvalidateFooter();
      if (temporary && _statusTimer != null)
      {
        _statusTimer.Stop();
        _statusTimer.Start();
      }
    }

    private void NotifyLiveChange()
    {
      if (_engine.IsRunning || _countingDown)
        SetStatus("参数已修改，将在下次开始时生效", Theme.Warn, true);
    }

    private void CommitEditors()
    {
      _numInterval.Commit();
      _numHold.Commit();
      _numDuration.Commit();
    }

    private void ScheduleSave()
    {
      if (_saveTimer == null) return;
      _saveTimer.Stop();
      _saveTimer.Start();
    }

    private void SaveSettingsNow()
    {
      try
      {
        _settings.Save();
      }
      catch (Exception ex)
      {
        SetStatus("设置保存失败：" + ex.Message, Theme.Danger, true);
      }
    }

    private void InvalidateFooter()
    {
      if (IsDisposed) return;
      Invalidate(new Rectangle(0, ClientSize.Height - Theme.S(40), ClientSize.Width, Theme.S(40)));
    }

    private void UpdateWindowRegion()
    {
      if (Width <= 0 || Height <= 0) return;
      using (GraphicsPath path = Theme.RoundRect(new Rectangle(0, 0, Width, Height), Theme.S(12)))
      {
        Region old = Region;
        Region = new Region(path);
        if (old != null) old.Dispose();
      }
    }

    // ------------------------------------------------------------------
    // 布局辅助
    // ------------------------------------------------------------------

    /// <summary>卡片内部的实色背景（用于让圆角子控件的四角与卡片一致）。</summary>
    private static Color ContentBackColor(Control parent)
    {
      RoundedPanel panel = parent as RoundedPanel;
      return panel != null ? panel.Fill : parent.BackColor;
    }

    private RoundedPanel AddCard(int x, int y, int w, int h, string title, string hint)
    {
      RoundedPanel card = new RoundedPanel();
      card.Bounds = new Rectangle(Theme.S(x), Theme.S(y), Theme.S(w), Theme.S(h));
      card.Radius = 14;
      card.Fill = Theme.Panel;
      card.BorderColor = Theme.Line;
      card.BackColor = Theme.Bg;
      Controls.Add(card);

      AddLabel(card, title, 15.5f, Theme.Text, 18, 14, 260, 24,
        ContentAlignment.MiddleLeft, FontStyle.Bold);
      if (hint != null)
      {
        AddLabel(card, hint, 12f, Theme.Text3, w - 218, 16, 200, 22,
          ContentAlignment.MiddleRight, FontStyle.Regular);
      }
      return card;
    }

    private Label AddLabel(Control parent, string text, float px, Color color,
      int x, int y, int w, int h, ContentAlignment align, FontStyle style)
    {
      Label label = new Label();
      label.Text = text;
      label.Font = Theme.Font(px, style);
      label.ForeColor = color;
      label.BackColor = ContentBackColor(parent);
      label.TextAlign = align;
      label.AutoSize = false;
      label.UseCompatibleTextRendering = false;
      label.Bounds = new Rectangle(Theme.S(x), Theme.S(y), Theme.S(w), Theme.S(h));
      parent.Controls.Add(label);
      return label;
    }

    private ChipButton AddChip(Control parent, string text, int x, int y, int w, int h,
      EventHandler onClick)
    {
      ChipButton chip = new ChipButton();
      chip.Text = text;
      chip.Bounds = new Rectangle(Theme.S(x), Theme.S(y), Theme.S(w), Theme.S(h));
      chip.BackColor = ContentBackColor(parent);
      if (onClick != null) chip.Click += onClick;
      parent.Controls.Add(chip);
      return chip;
    }

    private void AddDivider(Control parent, int x, int y, int w)
    {
      Panel line = new Panel();
      line.BackColor = Theme.Line;
      line.Bounds = new Rectangle(Theme.S(x), Theme.S(y), Theme.S(w), 1);
      parent.Controls.Add(line);
    }

    // ------------------------------------------------------------------
    // 绘制与窗口行为
    // ------------------------------------------------------------------

    protected override void OnPaint(PaintEventArgs e)
    {
      base.OnPaint(e);
      Graphics g = e.Graphics;
      g.SmoothingMode = SmoothingMode.AntiAlias;

      TextRenderer.DrawText(g, "TSMOUSE", Theme.Font(23f, FontStyle.Bold),
        new Rectangle(Theme.S(24), Theme.S(8), Theme.S(140), Theme.S(36)),
        Theme.Brand, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

      TextRenderer.DrawText(g, "AUTO CLICKER", Theme.Font(10f, FontStyle.Bold),
        new Rectangle(Theme.S(162), Theme.S(18), Theme.S(160), Theme.S(18)),
        Theme.Text3, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

      TextRenderer.DrawText(g, "鼠标连点器 · v" + AppInfo.Version + " · 作者：" + AppInfo.Author, Theme.Font(12f),
        new Rectangle(Theme.S(24), Theme.S(42), Theme.S(360), Theme.S(18)),
        Theme.Text3, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

      using (Pen linePen = new Pen(Theme.Line))
      {
        g.DrawLine(linePen, Theme.S(20), Theme.S(68), Width - Theme.S(20), Theme.S(68));
      }

      int footerTop = ClientSize.Height - Theme.S(40);
      using (Pen linePen = new Pen(Theme.Line))
      {
        g.DrawLine(linePen, Theme.S(20), footerTop, Width - Theme.S(20), footerTop);
      }
      using (SolidBrush dotBrush = new SolidBrush(_statusColor))
      {
        g.FillEllipse(dotBrush, Theme.S(26), footerTop + Theme.S(17), Theme.S(6), Theme.S(6));
      }
      TextRenderer.DrawText(g, _statusText, Theme.Font(11.5f),
        new Rectangle(Theme.S(38), footerTop, Theme.S(500), Theme.S(40)),
        _statusColor,
        TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
        TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

      TextRenderer.DrawText(g, "最小 1 ms · 最大 60000 ms · v" + AppInfo.Version,
        Theme.Font(11f),
        new Rectangle(Width - Theme.S(380), footerTop, Theme.S(356), Theme.S(40)),
        Theme.Text3,
        TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

      using (GraphicsPath path = Theme.RoundRect(new Rectangle(0, 0, Width - 1, Height - 1), Theme.S(12)))
      {
        using (Pen border = new Pen(Theme.Line))
        {
          g.DrawPath(border, path);
        }
      }
    }

    protected override void OnResize(EventArgs e)
    {
      base.OnResize(e);
      UpdateWindowRegion();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
      if (e.Button == MouseButtons.Left && e.Y <= Theme.S(68))
      {
        Native.ReleaseCapture();
        Native.SendMessage(Handle, Native.WM_NCLBUTTONDOWN, (IntPtr)Native.HTCAPTION, IntPtr.Zero);
      }
      base.OnMouseDown(e);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
      base.OnHandleCreated(e);
      _handleReady = true;
      ApplyHotkeys();
    }

    protected override void OnShown(EventArgs e)
    {
      base.OnShown(e);
      ActiveControl = null;
      UpdateDefaultStatus();
    }

    protected override void WndProc(ref Message m)
    {
      if (m.Msg == Native.WM_HOTKEY && !_closing)
      {
        int id = m.WParam.ToInt32();
        try
        {
          if (id == ID_HOTKEY_START && !_hotkeysSuspended)
          {
            BeginInvoke(new MethodInvoker(delegate
            {
              if (!_hotkeysSuspended && !_engine.IsRunning && !_countingDown) StartRun(false);
            }));
          }
          else if (id == ID_HOTKEY_STOP && !_hotkeysSuspended)
          {
            BeginInvoke(new MethodInvoker(delegate
            {
              if (_hotkeysSuspended) return;
              if (_engine.IsRunning) StopRun();
              else if (_countingDown) CancelCountdown();
            }));
          }
        }
        catch
        {
          // 窗口正在销毁时忽略
        }
      }
      base.WndProc(ref m);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
      CommitEditors();

      if (_countingDown)
      {
        _countingDown = false;
        _pendingConfig = null;
        if (_countdownTimer != null) _countdownTimer.Stop();
      }

      if (_engine.IsRunning)
      {
        DialogResult result = MessageBox.Show(
          "连点正在运行，确定要停止并退出吗？",
          AppInfo.Name,
          MessageBoxButtons.YesNo,
          MessageBoxIcon.Question);
        if (result != DialogResult.Yes)
        {
          e.Cancel = true;
          base.OnFormClosing(e);
          return;
        }
      }

      _closing = true;
      try { _engine.Stop(); }
      catch { }
      SaveSettingsNow();
      UnregisterHotkeys();
      base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
      if (disposing)
      {
        if (_uiTimer != null) { _uiTimer.Stop(); _uiTimer.Dispose(); }
        if (_saveTimer != null) { _saveTimer.Stop(); _saveTimer.Dispose(); }
        if (_statusTimer != null) { _statusTimer.Stop(); _statusTimer.Dispose(); }
        if (_countdownTimer != null) { _countdownTimer.Stop(); _countdownTimer.Dispose(); }
        _engine.Dispose();
      }
      base.Dispose(disposing);
    }
  }
}
