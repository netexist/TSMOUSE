using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace TsMouse
{
  /// <summary>
  /// 全局配色与尺寸缩放。
  /// 配色直接取自 TSRVC 深色主题：背景 #0F1115、面板 #171A20、品牌绿 #22C55E。
  /// </summary>
  internal static class Theme
  {
    public static readonly Color Bg = Hex("0F1115");
    public static readonly Color Panel = Hex("171A20");
    public static readonly Color Panel2 = Hex("1E222A");
    public static readonly Color Line = Hex("262B33");
    public static readonly Color Line2 = Hex("323844");
    public static readonly Color Text = Hex("E6E9EE");
    public static readonly Color Text2 = Hex("8B95A3");
    public static readonly Color Text3 = Hex("5C6675");
    public static readonly Color Brand = Hex("22C55E");
    public static readonly Color BrandHover = Hex("2BD96B");
    public static readonly Color Brand2 = Hex("16A34A");
    public static readonly Color OnBrand = Hex("08130C");
    public static readonly Color Danger = Hex("EF4444");
    public static readonly Color DangerHover = Hex("F05252");
    public static readonly Color Danger2 = Hex("DC2626");
    public static readonly Color Warn = Hex("F59E0B");
    public static readonly Color Deep = Hex("0B0D11");

    // 半透明色统一用「与面板混合」的实色，避免 GDI+ 叠加发灰
    public static readonly Color BrandSoft = Blend(Brand, Panel, 0.14f);
    public static readonly Color BrandSoft2 = Blend(Brand, Panel2, 0.16f);
    public static readonly Color DangerSoft = Blend(Danger, Panel, 0.14f);
    public static readonly Color WarnSoft = Blend(Warn, Panel, 0.14f);

    private static float _scale = 1f;
    private static readonly Dictionary<string, Font> FontCache = new Dictionary<string, Font>();

    public static float Scale { get { return _scale; } }

    /// <summary>
    /// 根据系统 DPI 计算缩放；同时限制窗口不能超出当前屏幕工作区。
    /// 字体用像素单位创建，所以缩放对布局和文字同时生效，避免高 DPI 发虚。
    /// </summary>
    public static void Init()
    {
      float dpiScale = 1f;
      using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
      {
        dpiScale = g.DpiX / 96f;
      }

      Rectangle wa = Screen.PrimaryScreen.WorkingArea;
      float fitW = (wa.Width - 40f) / 940f;
      float fitH = (wa.Height - 40f) / 720f;
      float s = Math.Min(dpiScale, Math.Min(fitW, fitH));
      if (s < 0.75f) s = 0.75f;
      if (s > 2f) s = 2f;
      _scale = s;
    }

    public static int S(int value)
    {
      return (int)Math.Round(value * _scale);
    }

    public static float SF(float value)
    {
      return value * _scale;
    }

    /// <summary>像素字号，避免 WinForms 自动按 pt 二次缩放。</summary>
    public static Font Font(float px)
    {
      return Font(px, FontStyle.Regular);
    }

    public static Font Font(float px, FontStyle style)
    {
      string key = px.ToString("0.##", CultureInfo.InvariantCulture) + "|" + ((int)style);
      Font font;
      if (FontCache.TryGetValue(key, out font)) return font;
      font = new Font("Microsoft YaHei UI", SF(px), style, GraphicsUnit.Pixel);
      FontCache[key] = font;
      return font;
    }

    public static Color Hex(string hex)
    {
      string h = hex.TrimStart('#');
      int rgb = int.Parse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
      return Color.FromArgb(255, (rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
    }

    public static Color Blend(Color fg, Color bg, float alpha)
    {
      if (alpha < 0f) alpha = 0f;
      if (alpha > 1f) alpha = 1f;
      return Color.FromArgb(
        255,
        (int)Math.Round(fg.R * alpha + bg.R * (1f - alpha)),
        (int)Math.Round(fg.G * alpha + bg.G * (1f - alpha)),
        (int)Math.Round(fg.B * alpha + bg.B * (1f - alpha)));
    }

    /// <summary>生成圆角矩形路径，调用方负责 Dispose。</summary>
    public static GraphicsPath RoundRect(Rectangle rect, int radius)
    {
      GraphicsPath path = new GraphicsPath();
      int d = radius * 2;
      if (d <= 0)
      {
        path.AddRectangle(rect);
        return path;
      }
      if (d > rect.Width) d = rect.Width;
      if (d > rect.Height) d = rect.Height;
      path.AddArc(rect.X, rect.Y, d, d, 180, 90);
      path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
      path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
      path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
      path.CloseFigure();
      return path;
    }
  }
}
