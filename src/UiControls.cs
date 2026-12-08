using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TsMouse
{
  /// <summary>带圆角与描边的卡片容器。</summary>
  internal sealed class RoundedPanel : Panel
  {
    public int Radius = 14;
    public Color Fill = Theme.Panel;
    public Color BorderColor = Theme.Line;

    public RoundedPanel()
    {
      SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
               ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
      BackColor = Theme.Bg;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
      e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
      Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
      using (GraphicsPath path = Theme.RoundRect(r, Theme.S(Radius)))
      {
        using (SolidBrush b = new SolidBrush(Fill))
        {
          e.Graphics.FillPath(b, path);
        }
        using (Pen p = new Pen(BorderColor))
        {
          e.Graphics.DrawPath(p, path);
        }
      }
      base.OnPaint(e);
    }
  }

  /// <summary>可选中状态的胶囊按钮，用于目标/动作/运行方式选择。</summary>
  internal sealed class ChipButton : Control
  {
    private bool _hover;
    private bool _checked;

    public bool Checked
    {
      get { return _checked; }
      set
      {
        if (_checked == value) return;
        _checked = value;
        Invalidate();
      }
    }

    public ChipButton()
    {
      SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
               ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
      SetStyle(ControlStyles.Selectable, false);
      BackColor = Theme.Panel;
      Font = Theme.Font(13f);
      Cursor = Cursors.Hand;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
      e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
      Color fill = Theme.Panel2;
      Color border = Theme.Line2;
      Color text = Theme.Text2;

      if (!Enabled)
      {
        fill = Theme.Panel2;
        border = Theme.Line;
        text = Theme.Text3;
      }
      else if (Checked)
      {
        fill = Theme.BrandSoft2;
        border = Theme.Brand;
        text = Theme.Brand;
      }
      else if (_hover)
      {
        fill = Theme.Hex("232831");
        border = Theme.Line2;
        text = Theme.Text;
      }

      Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
      using (GraphicsPath path = Theme.RoundRect(r, Theme.S(8)))
      {
        using (SolidBrush b = new SolidBrush(fill))
        {
          e.Graphics.FillPath(b, path);
        }
        using (Pen p = new Pen(border))
        {
          e.Graphics.DrawPath(p, path);
        }
      }

      TextRenderer.DrawText(
        e.Graphics, Text, Font, r, text,
        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
        TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }
  }

  internal enum ButtonKind
  {
    Primary,
    Secondary,
    Danger,
    Ghost
  }

  internal enum ButtonGlyph
  {
    None,
    Minimize,
    Close
  }

  /// <summary>自绘圆角按钮（主按钮、次要按钮、关闭/最小化）。</summary>
  internal sealed class FlatButton : Control
  {
    private bool _hover;
    private bool _pressed;

    public ButtonKind Kind = ButtonKind.Secondary;
    public ButtonGlyph Glyph = ButtonGlyph.None;
    public int Corner = 10;

    public FlatButton()
    {
      SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
               ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
      SetStyle(ControlStyles.Selectable, false);
      BackColor = Theme.Bg;
      Font = Theme.Font(14f, FontStyle.Bold);
      Cursor = Cursors.Hand;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
      e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
      Color fill;
      Color border;
      Color text;
      ResolveColors(out fill, out border, out text);

      Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
      using (GraphicsPath path = Theme.RoundRect(r, Theme.S(Corner)))
      {
        using (SolidBrush b = new SolidBrush(fill))
        {
          e.Graphics.FillPath(b, path);
        }
        if (border.A > 0)
        {
          using (Pen p = new Pen(border))
          {
            e.Graphics.DrawPath(p, path);
          }
        }
      }

      if (Glyph == ButtonGlyph.None)
      {
        TextRenderer.DrawText(
          e.Graphics, Text, Font, r, text,
          TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
          TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
      }
      else
      {
        DrawGlyph(e.Graphics, text);
      }
    }

    private void ResolveColors(out Color fill, out Color border, out Color text)
    {
      if (Kind == ButtonKind.Primary)
      {
        fill = _pressed ? Theme.Brand2 : (_hover ? Theme.BrandHover : Theme.Brand);
        border = Color.Transparent;
        text = Theme.OnBrand;
        if (!Enabled) { fill = Theme.Panel2; text = Theme.Text3; }
      }
      else if (Kind == ButtonKind.Danger)
      {
        fill = _pressed ? Theme.Danger2 : (_hover ? Theme.DangerHover : Theme.Danger);
        border = Color.Transparent;
        text = Color.White;
        if (!Enabled) { fill = Theme.Panel2; text = Theme.Text3; }
      }
      else if (Kind == ButtonKind.Ghost)
      {
        fill = _pressed ? Theme.Panel : (_hover ? Theme.Panel2 : BackColor);
        border = Color.Transparent;
        text = _hover ? Theme.Text : Theme.Text2;
        if (!Enabled) text = Theme.Text3;
      }
      else
      {
        fill = _pressed ? Theme.Hex("15181D") : (_hover ? Theme.Hex("232831") : Theme.Panel2);
        border = _hover ? Theme.Line2 : Theme.Line;
        text = _hover ? Theme.Text : Theme.Text2;
        if (!Enabled) { fill = Theme.Panel2; border = Theme.Line; text = Theme.Text3; }
      }
    }

    private void DrawGlyph(Graphics graphics, Color color)
    {
      using (Pen p = new Pen(color, Theme.SF(1.8f)))
      {
        p.StartCap = LineCap.Round;
        p.EndCap = LineCap.Round;
        int cx = Width / 2;
        int cy = Height / 2;
        int half = Theme.S(5);
        if (Glyph == ButtonGlyph.Minimize)
        {
          graphics.DrawLine(p, cx - half, cy, cx + half, cy);
        }
        else
        {
          graphics.DrawLine(p, cx - half, cy - half, cx + half, cy + half);
          graphics.DrawLine(p, cx - half, cy + half, cx + half, cy - half);
        }
      }
    }
  }

  /// <summary>自绘滑杆，范围与步进由外部指定。</summary>
  internal sealed class FlatSlider : Control
  {
    public int Min = 1;
    public int Max = 1000;
    public int WheelStep = 5;

    private int _value = 50;
    private bool _dragging;

    public event EventHandler ValueChanged;

    public FlatSlider()
    {
      SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
               ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
      BackColor = Theme.Panel;
      Cursor = Cursors.Hand;
      TabStop = true;
    }

    public int Value
    {
      get { return _value; }
      set { SetValue(value, true); }
    }

    public void SetValue(int value, bool fire)
    {
      if (value < Min) value = Min;
      if (value > Max) value = Max;
      if (value == _value) return;
      _value = value;
      Invalidate();
      if (fire && ValueChanged != null) ValueChanged(this, EventArgs.Empty);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
      if (e.Button == MouseButtons.Left && Enabled)
      {
        _dragging = true;
        Capture = true;
        SetFromX(e.X);
      }
      base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
      if (_dragging) SetFromX(e.X);
      base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
      if (_dragging)
      {
        _dragging = false;
        Capture = false;
      }
      base.OnMouseUp(e);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
      if (Enabled)
      {
        int delta = e.Delta > 0 ? WheelStep : -WheelStep;
        SetValue(_value + delta, true);
      }
      base.OnMouseWheel(e);
    }

    protected override bool IsInputKey(Keys keyData)
    {
      if (keyData == Keys.Left || keyData == Keys.Right ||
          keyData == Keys.Home || keyData == Keys.End ||
          keyData == Keys.PageUp || keyData == Keys.PageDown)
        return true;
      return base.IsInputKey(keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
      if (Enabled)
      {
        if (e.KeyCode == Keys.Left) SetValue(_value - 1, true);
        else if (e.KeyCode == Keys.Right) SetValue(_value + 1, true);
        else if (e.KeyCode == Keys.PageDown) SetValue(_value - 10, true);
        else if (e.KeyCode == Keys.PageUp) SetValue(_value + 10, true);
        else if (e.KeyCode == Keys.Home) SetValue(Min, true);
        else if (e.KeyCode == Keys.End) SetValue(Max, true);
      }
      base.OnKeyDown(e);
    }

    private void SetFromX(int x)
    {
      int left = Theme.S(8);
      int right = Width - Theme.S(8);
      int thumb = Theme.S(7);
      int usable = Math.Max(1, right - left - thumb * 2);
      int px = x - left - thumb;
      if (px < 0) px = 0;
      if (px > usable) px = usable;
      int value = Min + (int)Math.Round((Max - Min) * (px / (double)usable));
      SetValue(value, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
      e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
      int margin = Theme.S(8);
      int trackH = Theme.S(6);
      int thumbR = Theme.S(7);
      int trackY = (Height - trackH) / 2;
      Rectangle track = new Rectangle(margin, trackY, Width - margin * 2, trackH);

      Color trackColor = Enabled ? Theme.Line : Theme.Hex("1B1F26");
      using (GraphicsPath path = Theme.RoundRect(track, trackH / 2))
      {
        using (SolidBrush b = new SolidBrush(trackColor))
        {
          e.Graphics.FillPath(b, path);
        }
      }

      double ratio = (Max == Min) ? 0 : (_value - Min) / (double)(Max - Min);
      int usable = Math.Max(1, track.Width - thumbR * 2);
      int cx = track.Left + thumbR + (int)Math.Round(usable * ratio);
      int cy = track.Top + trackH / 2;

      Rectangle fillRect = new Rectangle(track.Left, track.Top, Math.Max(0, cx - track.Left), trackH);
      if (fillRect.Width > 0)
      {
        using (GraphicsPath path = Theme.RoundRect(fillRect, trackH / 2))
        {
          using (SolidBrush b = new SolidBrush(Enabled ? Theme.Brand : Theme.Line2))
          {
            e.Graphics.FillPath(b, path);
          }
        }
      }

      Rectangle shadow = new Rectangle(cx - thumbR + 1, cy - thumbR + 1, thumbR * 2, thumbR * 2);
      using (SolidBrush b = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
      {
        e.Graphics.FillEllipse(b, shadow);
      }
      Rectangle thumb = new Rectangle(cx - thumbR, cy - thumbR, thumbR * 2, thumbR * 2);
      using (SolidBrush b = new SolidBrush(Enabled ? Theme.Hex("F2F5F8") : Theme.Text3))
      {
        e.Graphics.FillEllipse(b, thumb);
      }
      using (Pen p = new Pen(Enabled ? Theme.Brand : Theme.Line2, Theme.SF(2f)))
      {
        e.Graphics.DrawEllipse(p, thumb);
      }
    }
  }

  /// <summary>只允许数字的输入框，带单位后缀与自动阈值修正。</summary>
  internal sealed class NumberBox : Control
  {
    private readonly TextBox _box;
    private int _value;
    private int _suffixWidth;

    public int Min = 0;
    public int Max = 100;
    public string Suffix = "";
    public event EventHandler ValueChanged;

    public NumberBox()
    {
      SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
               ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
      BackColor = Theme.Panel;
      TabStop = false;
      Cursor = Cursors.IBeam;

      _box = new TextBox();
      _box.BorderStyle = BorderStyle.None;
      _box.BackColor = Theme.Panel2;
      _box.ForeColor = Theme.Text;
      _box.Font = Theme.Font(13.5f);
      _box.TextAlign = HorizontalAlignment.Right;
      _box.MaxLength = 6;
      _box.ShortcutsEnabled = true;
      _box.Text = "0";
      _box.KeyPress += OnBoxKeyPress;
      _box.KeyDown += OnBoxKeyDown;
      _box.Leave += delegate { Commit(); Invalidate(); };
      _box.Enter += delegate { Invalidate(); };
      _box.MouseWheel += OnBoxMouseWheel;
      Controls.Add(_box);
    }

    public int Value
    {
      get { return _value; }
      set { SetValue(value, true); }
    }

    public void SetValue(int value, bool fire)
    {
      value = Clamp(value);
      bool changed = value != _value;
      _value = value;
      SyncText();
      if (changed && fire && ValueChanged != null) ValueChanged(this, EventArgs.Empty);
    }

    /// <summary>把输入框里正在编辑的文字提交为最终值。</summary>
    public void Commit()
    {
      int parsed;
      if (!int.TryParse(_box.Text.Trim(), out parsed))
      {
        SyncText();
        return;
      }
      bool changed = parsed != _value;
      parsed = Clamp(parsed);
      _value = parsed;
      SyncText();
      if (changed && ValueChanged != null) ValueChanged(this, EventArgs.Empty);
    }

    protected override void OnResize(EventArgs e)
    {
      base.OnResize(e);
      int suffix = GetSuffixWidth();
      _box.Bounds = new Rectangle(
        Theme.S(10),
        Math.Max(0, (Height - _box.PreferredHeight) / 2),
        Math.Max(Theme.S(20), Width - suffix - Theme.S(18)),
        _box.PreferredHeight);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
      _box.Focus();
      _box.SelectAll();
      base.OnMouseDown(e);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
      Step(e.Delta > 0 ? 1 : -1);
      base.OnMouseWheel(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
      e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
      Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
      Color border = !Enabled ? Theme.Line : (_box.Focused ? Theme.Brand : Theme.Line2);
      using (GraphicsPath path = Theme.RoundRect(r, Theme.S(9)))
      {
        using (SolidBrush b = new SolidBrush(Theme.Panel2))
        {
          e.Graphics.FillPath(b, path);
        }
        using (Pen p = new Pen(border))
        {
          e.Graphics.DrawPath(p, path);
        }
      }

      if (!string.IsNullOrEmpty(Suffix))
      {
        int suffix = GetSuffixWidth();
        Rectangle sr = new Rectangle(Width - suffix - Theme.S(4), 0, suffix, Height);
        TextRenderer.DrawText(
          e.Graphics, Suffix, Theme.Font(11.5f), sr,
          Enabled ? Theme.Text3 : Theme.Hex("444C58"),
          TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
      }
    }

    private int GetSuffixWidth()
    {
      if (string.IsNullOrEmpty(Suffix)) return 0;
      _suffixWidth = TextRenderer.MeasureText(Suffix, Theme.Font(11.5f)).Width + Theme.S(16);
      return _suffixWidth;
    }

    private void SyncText()
    {
      string text = _value.ToString();
      if (_box.Text != text) _box.Text = text;
    }

    private int Clamp(int value)
    {
      if (value < Min) return Min;
      if (value > Max) return Max;
      return value;
    }

    private void Step(int delta)
    {
      if (!Enabled) return;
      SetValue(_value + delta, true);
    }

    private void OnBoxKeyPress(object sender, KeyPressEventArgs e)
    {
      if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
      {
        e.Handled = true;
      }
    }

    private void OnBoxKeyDown(object sender, KeyEventArgs e)
    {
      if (e.KeyCode == Keys.Up) { Step(1); e.SuppressKeyPress = true; }
      else if (e.KeyCode == Keys.Down) { Step(-1); e.SuppressKeyPress = true; }
      else if (e.KeyCode == Keys.Enter) { Commit(); _box.SelectAll(); e.SuppressKeyPress = true; }
      else if (e.KeyCode == Keys.Escape) { SyncText(); _box.SelectAll(); e.SuppressKeyPress = true; }
    }

    private void OnBoxMouseWheel(object sender, MouseEventArgs e)
    {
      Step(e.Delta > 0 ? 1 : -1);
    }
  }

  internal enum CaptureMode
  {
    Hotkey,
    SingleKey
  }

  /// <summary>点击后进入“按键捕获”状态的输入框，支持快捷键与单个按键。</summary>
  internal sealed class KeyCaptureBox : Control
  {
    private bool _capturing;
    private HotkeyMods _previewMods = HotkeyMods.None;
    private Hotkey _combo;

    public CaptureMode Mode = CaptureMode.Hotkey;

    public Hotkey Combo
    {
      get { return _combo; }
      set { _combo = value; Invalidate(); }
    }

    public event EventHandler ComboChanged;
    public event EventHandler CaptureStateChanged;

    public bool IsCapturing { get { return _capturing; } }

    public KeyCaptureBox()
    {
      SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
               ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
      BackColor = Theme.Panel;
      Font = Theme.Font(13f);
      Cursor = Cursors.Hand;
      TabStop = true;
    }

    public void SetCombo(Hotkey combo)
    {
      Combo = combo;
      Invalidate();
    }

    public void BeginCapture()
    {
      if (_capturing || !Enabled) return;
      _capturing = true;
      _previewMods = HotkeyMods.None;
      Focus();
      Invalidate();
      if (CaptureStateChanged != null) CaptureStateChanged(this, EventArgs.Empty);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
      if (_capturing) return;
      if (e.Button == MouseButtons.Right)
      {
        Combo = new Hotkey(HotkeyMods.None, Keys.None);
        Invalidate();
        if (ComboChanged != null) ComboChanged(this, EventArgs.Empty);
      }
      else if (e.Button == MouseButtons.Left)
      {
        BeginCapture();
      }
      base.OnMouseDown(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
      if (!_capturing)
      {
        base.OnKeyDown(e);
        return;
      }

      e.SuppressKeyPress = true;
      if (e.KeyCode == Keys.Escape)
      {
        EndCapture(false, Combo);
        return;
      }

      bool modifier = KeyNames.IsModifier(e.KeyCode);
      if (Mode == CaptureMode.SingleKey)
      {
        if (modifier) return;
        EndCapture(true, new Hotkey(HotkeyMods.None, e.KeyCode));
        return;
      }

      if (modifier)
      {
        _previewMods = KeyNames.ModsFromKeys(e.Modifiers | e.KeyCode);
        Invalidate();
        return;
      }

      EndCapture(true, new Hotkey(KeyNames.ModsFromKeys(e.Modifiers), e.KeyCode));
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
      if (_capturing && KeyNames.IsModifier(e.KeyCode))
      {
        _previewMods = KeyNames.ModsFromKeys(Control.ModifierKeys);
        Invalidate();
      }
      base.OnKeyUp(e);
    }

    protected override void OnLostFocus(EventArgs e)
    {
      if (_capturing) EndCapture(false, Combo);
      base.OnLostFocus(e);
    }

    private void EndCapture(bool commit, Hotkey combo)
    {
      if (!_capturing) return;
      _capturing = false;
      _previewMods = HotkeyMods.None;
      if (commit) Combo = combo;
      Invalidate();
      if (CaptureStateChanged != null) CaptureStateChanged(this, EventArgs.Empty);
      if (commit && ComboChanged != null) ComboChanged(this, EventArgs.Empty);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
      e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
      Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
      Color border = _capturing ? Theme.Brand : Theme.Line2;
      if (!Enabled) border = Theme.Line;
      using (GraphicsPath path = Theme.RoundRect(r, Theme.S(9)))
      {
        using (SolidBrush b = new SolidBrush(Theme.Panel2))
        {
          e.Graphics.FillPath(b, path);
        }
        using (Pen p = new Pen(border))
        {
          e.Graphics.DrawPath(p, path);
        }
      }

      string text;
      Color color;
      if (_capturing)
      {
        if (_previewMods != HotkeyMods.None)
        {
          text = KeyNames.ModsText(_previewMods) + " + …";
        }
        else
        {
          text = Mode == CaptureMode.SingleKey ? "请按下任意键…" : "请按下快捷键…";
        }
        color = Theme.Brand;
      }
      else if (Combo.IsEmpty)
      {
        text = Mode == CaptureMode.SingleKey ? "点击后按键" : "未设置";
        color = Theme.Text3;
      }
      else
      {
        text = Mode == CaptureMode.SingleKey ? KeyNames.ToText(Combo.Key) : KeyNames.HotkeyText(Combo);
        color = Theme.Text;
      }

      Rectangle tr = new Rectangle(Theme.S(12), 0, Width - Theme.S(24), Height);
      TextRenderer.DrawText(
        e.Graphics, text, Font, tr, color,
        TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
        TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }
  }

  /// <summary>运行状态胶囊（待机 / 运行中 / 已完成）。</summary>
  internal sealed class StatePill : Control
  {
    public string Caption = "待机";
    public bool Active;
    public bool Pulse;

    public StatePill()
    {
      SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
               ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
      BackColor = Theme.Panel;
      Font = Theme.Font(12f, FontStyle.Bold);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
      e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
      Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
      Color fill = Active ? Theme.BrandSoft : Theme.Panel2;
      Color border = Active ? Theme.Brand : Theme.Line;
      Color text = Active ? Theme.Brand : Theme.Text2;

      using (GraphicsPath path = Theme.RoundRect(r, Height / 2))
      {
        using (SolidBrush b = new SolidBrush(fill))
        {
          e.Graphics.FillPath(b, path);
        }
        using (Pen p = new Pen(border))
        {
          e.Graphics.DrawPath(p, path);
        }
      }

      Color dot = Active
        ? (Pulse ? Theme.Brand : Theme.Blend(Theme.Brand, fill, 0.4f))
        : Theme.Text3;
      int cy = Height / 2;
      using (SolidBrush b = new SolidBrush(dot))
      {
        e.Graphics.FillEllipse(b, Theme.S(10), cy - Theme.S(3), Theme.S(6), Theme.S(6));
      }

      Rectangle tr = new Rectangle(Theme.S(21), 0, Width - Theme.S(27), Height);
      TextRenderer.DrawText(
        e.Graphics, Caption, Font, tr, text,
        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }
  }

  /// <summary>细进度条，用于限时连点的进度显示。</summary>
  internal sealed class ProgressTrack : Control
  {
    private double _value;

    public double Value
    {
      get { return _value; }
      set
      {
        if (value < 0) value = 0;
        if (value > 1) value = 1;
        _value = value;
        Invalidate();
      }
    }

    public ProgressTrack()
    {
      SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
               ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
      BackColor = Theme.Panel;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
      e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
      Rectangle track = new Rectangle(0, 0, Width, Height);
      using (GraphicsPath path = Theme.RoundRect(track, Height / 2))
      {
        using (SolidBrush b = new SolidBrush(Theme.Line))
        {
          e.Graphics.FillPath(b, path);
        }
      }

      int w = (int)Math.Round(Width * _value);
      if (w > 1)
      {
        Rectangle fill = new Rectangle(0, 0, w, Height);
        using (GraphicsPath path = Theme.RoundRect(fill, Height / 2))
        {
          using (SolidBrush b = new SolidBrush(Theme.Brand))
          {
            e.Graphics.FillPath(b, path);
          }
        }
      }
    }
  }
}
