using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MyProxy;

public class Preset
{
    public string Name;
    public Color A, B;
    public Preset(string n, Color a, Color b) { Name = n; A = a; B = b; }
}

public static class Theme
{
    public static readonly Color Bg = Color.FromArgb(13, 13, 17);
    public static readonly Color Panel = Color.FromArgb(20, 20, 26);
    public static readonly Color Card = Color.FromArgb(27, 27, 35);
    public static readonly Color CardHover = Color.FromArgb(34, 34, 45);
    public static readonly Color Border = Color.FromArgb(46, 46, 60);
    public static readonly Color Text = Color.FromArgb(236, 236, 246);
    public static readonly Color Muted = Color.FromArgb(140, 140, 160);

    // акцентный градиент: по умолчанию мята -> пурпур
    public static Color A = Color.FromArgb(125, 240, 200);
    public static Color B = Color.FromArgb(178, 134, 255);

    public static readonly Preset[] Presets = new Preset[]
    {
        new Preset("Мята и пурпур", Color.FromArgb(125, 240, 200), Color.FromArgb(178, 134, 255)),
        new Preset("Лагуна",        Color.FromArgb(110, 200, 255), Color.FromArgb(150, 130, 255)),
        new Preset("Сирень",        Color.FromArgb(200, 150, 255), Color.FromArgb(255, 150, 200)),
        new Preset("Закат",         Color.FromArgb(255, 170, 120), Color.FromArgb(235, 110, 190)),
        new Preset("Лайм",          Color.FromArgb(190, 240, 120), Color.FromArgb(90, 210, 200)),
    };

    public static void Apply(int i)
    {
        if (i < 0 || i >= Presets.Length) i = 0;
        A = Presets[i].A;
        B = Presets[i].B;
    }

    public static readonly Font Regular = new Font("Segoe UI", 10f);
    public static readonly Font Small = new Font("Segoe UI", 9f);
    public static readonly Font Tiny = new Font("Segoe UI Semibold", 8f);
    public static readonly Font Semi = new Font("Segoe UI Semibold", 11.5f);
    public static readonly Font Btn = new Font("Segoe UI Semibold", 10f);
    public static readonly Font Big = new Font("Segoe UI Semibold", 20f);
    public static readonly Font Link = new Font("Segoe UI Semibold", 11f, FontStyle.Underline);
}

public static class Gfx
{
    [DllImport("user32.dll")] private static extern bool ReleaseCapture();
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int v, int size);
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] private static extern int SetWindowTheme(IntPtr h, string app, string ids);

    public static void Drag(IntPtr handle)
    {
        ReleaseCapture();
        SendMessage(handle, 0xA1, (IntPtr)2, IntPtr.Zero);
    }

    public static void RoundWindow(IntPtr handle)
    {
        try { int v = 2; DwmSetWindowAttribute(handle, 33, ref v, 4); } catch { }
    }

    public static void DarkScroll(IntPtr handle)
    {
        try { SetWindowTheme(handle, "DarkMode_Explorer", null); } catch { }
    }

    public static void Smooth(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
    }

    public static GraphicsPath Round(RectangleF r, float radius)
    {
        var p = new GraphicsPath();
        float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
        if (d <= 1f)
        {
            p.AddRectangle(r);
            return p;
        }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    private static StringFormat Make(StringAlignment a)
    {
        return new StringFormat
        {
            Alignment = a,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };
    }

    private static readonly StringFormat FNear = Make(StringAlignment.Near);
    private static readonly StringFormat FMid = Make(StringAlignment.Center);
    private static readonly StringFormat FFar = Make(StringAlignment.Far);

    public static void Str(Graphics g, string s, Font f, Brush b, RectangleF r, StringAlignment h)
    {
        var fmt = h == StringAlignment.Center ? FMid : h == StringAlignment.Far ? FFar : FNear;
        g.DrawString(s, f, b, r, fmt);
    }

    public static void Str(Graphics g, string s, Font f, Color c, RectangleF r, StringAlignment h)
    {
        using (var b = new SolidBrush(c)) Str(g, s, f, b, r, h);
    }

    public static Color Mix(Color a, Color b, float t)
    {
        return Color.FromArgb(
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));
    }

    public static string Describe(ProxyItem p)
    {
        return p.Type.ToString().ToUpperInvariant() + "  ·  " + p.Host + ":" + p.Port;
    }

    public static void DrawToggle(Graphics g, RectangleF r, bool on)
    {
        using (var path = Round(r, r.Height / 2f))
        {
            if (on)
            {
                using (var br = new LinearGradientBrush(r, Theme.A, Theme.B, 0f)) g.FillPath(br, path);
            }
            else
            {
                using (var br = new SolidBrush(Color.FromArgb(58, 58, 74))) g.FillPath(br, path);
            }
        }
        float k = r.Height - 8f;
        float x = on ? r.Right - 4f - k : r.X + 4f;
        using (var br = new SolidBrush(on ? Color.FromArgb(248, 248, 252) : Color.FromArgb(150, 150, 168)))
            g.FillEllipse(br, x, r.Y + 4f, k, k);
    }
}

public class FlatControl : Control
{
    public FlatControl()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
    }
}

public class BufferedPanel : Panel
{
    public BufferedPanel()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
    }
}

/// <summary>Скруглённая рамка для текстовых полей.</summary>
public class RoundedBox : BufferedPanel
{
    public bool Highlight;

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Gfx.Smooth(g);
        g.Clear(BackColor);
        if (Width < 6 || Height < 6) return;
        var r = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);
        using (var path = Gfx.Round(r, 10))
        {
            using (var b = new SolidBrush(Theme.Card)) g.FillPath(b, path);
            if (Highlight)
            {
                using (var gb = new LinearGradientBrush(r, Theme.A, Theme.B, 0f))
                using (var pen = new Pen(gb, 1.5f)) g.DrawPath(pen, path);
            }
            else
            {
                using (var pen = new Pen(Theme.Border, 1f)) g.DrawPath(pen, path);
            }
        }
    }
}

public class NavButton : FlatControl
{
    private bool _active, _hover;
    public bool Active { get { return _active; } set { _active = value; Invalidate(); } }

    public NavButton() { Cursor = Cursors.Hand; Height = 40; }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Gfx.Smooth(g);
        g.Clear(BackColor);
        if (Width < 20 || Height < 10) return;
        var r = new RectangleF(0, 0, Width - 1f, Height - 1f);
        using (var path = Gfx.Round(r, 10))
        {
            if (_active)
            {
                using (var br = new LinearGradientBrush(r, Color.FromArgb(48, Theme.A), Color.FromArgb(48, Theme.B), 0f))
                    g.FillPath(br, path);
            }
            else if (_hover)
            {
                using (var br = new SolidBrush(Color.FromArgb(16, 255, 255, 255))) g.FillPath(br, path);
            }
        }
        using (var dot = new SolidBrush(_active ? Gfx.Mix(Theme.A, Theme.B, 0.5f) : Color.FromArgb(70, 70, 88)))
            g.FillEllipse(dot, 16f, Height / 2f - 4f, 8f, 8f);
        Gfx.Str(g, Text, Theme.Regular, _active || _hover ? Theme.Text : Theme.Muted,
            new RectangleF(38, 0, Width - 46, Height), StringAlignment.Near);
    }
}

public class GradientButton : FlatControl
{
    public bool Secondary;
    private bool _hover;

    public GradientButton() { Cursor = Cursors.Hand; Height = 40; }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Gfx.Smooth(g);
        g.Clear(BackColor);
        if (Width < 20 || Height < 10) return;
        var r = new RectangleF(0, 0, Width - 1f, Height - 1f);
        Color textColor;
        using (var path = Gfx.Round(r, 10))
        {
            if (!Enabled)
            {
                using (var br = new SolidBrush(Color.FromArgb(46, 46, 58))) g.FillPath(br, path);
                textColor = Theme.Muted;
            }
            else if (Secondary)
            {
                using (var br = new SolidBrush(_hover ? Theme.CardHover : Theme.Card)) g.FillPath(br, path);
                using (var pen = new Pen(Theme.Border, 1f)) g.DrawPath(pen, path);
                textColor = Theme.Text;
            }
            else
            {
                using (var br = new LinearGradientBrush(r, Theme.A, Theme.B, 0f)) g.FillPath(br, path);
                if (_hover)
                    using (var br = new SolidBrush(Color.FromArgb(34, 255, 255, 255))) g.FillPath(br, path);
                textColor = Color.FromArgb(14, 14, 18);
            }
        }
        Gfx.Str(g, Text, Theme.Btn, textColor, new RectangleF(0, 0, Width, Height), StringAlignment.Center);
    }
}

public class SegmentControl : FlatControl
{
    private readonly string[] _items;
    private int _index;
    public event Action Changed;

    public int Index { get { return _index; } set { _index = value; Invalidate(); } }

    public SegmentControl(string[] items) { _items = items; Cursor = Cursors.Hand; }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        float w = (Width - 8f) / _items.Length;
        int i = (int)((e.X - 4f) / w);
        if (i < 0) i = 0;
        if (i >= _items.Length) i = _items.Length - 1;
        if (i != _index)
        {
            _index = i;
            Invalidate();
            if (Changed != null) Changed();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Gfx.Smooth(g);
        g.Clear(BackColor);
        if (Width < 30 || Height < 14) return;
        var r = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);
        using (var path = Gfx.Round(r, 10))
        {
            using (var b = new SolidBrush(Theme.Card)) g.FillPath(b, path);
            using (var pen = new Pen(Theme.Border, 1f)) g.DrawPath(pen, path);
        }
        float w = (Width - 8f) / _items.Length;
        for (int i = 0; i < _items.Length; i++)
        {
            var sr = new RectangleF(4f + i * w, 4f, w, Height - 8f);
            if (i == _index)
            {
                using (var path = Gfx.Round(sr, 7))
                using (var br = new LinearGradientBrush(sr, Theme.A, Theme.B, 0f))
                    g.FillPath(br, path);
            }
            Gfx.Str(g, _items[i], Theme.Btn, i == _index ? Color.FromArgb(14, 14, 18) : Theme.Muted,
                sr, StringAlignment.Center);
        }
    }
}

public class CaptionButton : FlatControl
{
    public bool IsClose;
    private bool _hover;

    public CaptionButton() { Cursor = Cursors.Default; }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Gfx.Smooth(g);
        g.Clear(BackColor);
        if (_hover)
        {
            using (var b = new SolidBrush(IsClose ? Color.FromArgb(220, 60, 70) : Color.FromArgb(34, 255, 255, 255)))
                g.FillRectangle(b, 0, 0, Width, Height);
        }
        float cx = Width / 2f, cy = Height / 2f;
        using (var pen = new Pen(Theme.Text, 1.4f))
        {
            if (IsClose)
            {
                g.DrawLine(pen, cx - 5, cy - 5, cx + 5, cy + 5);
                g.DrawLine(pen, cx - 5, cy + 5, cx + 5, cy - 5);
            }
            else
            {
                g.DrawLine(pen, cx - 5, cy, cx + 5, cy);
            }
        }
    }
}

public class SwatchButton : FlatControl
{
    public Preset Preset;
    public bool Selected;
    private bool _hover;

    public SwatchButton(Preset p) { Preset = p; Cursor = Cursors.Hand; }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Gfx.Smooth(g);
        g.Clear(BackColor);
        if (Width < 40 || Height < 40) return;
        var r = new RectangleF(1f, 1f, Width - 3f, Height - 3f);
        using (var path = Gfx.Round(r, 14))
        {
            using (var b = new SolidBrush(_hover ? Theme.CardHover : Theme.Card)) g.FillPath(b, path);
            if (Selected)
            {
                using (var gb = new LinearGradientBrush(r, Preset.A, Preset.B, 0f))
                using (var pen = new Pen(gb, 2f)) g.DrawPath(pen, path);
            }
            else
            {
                using (var pen = new Pen(Theme.Border, 1f)) g.DrawPath(pen, path);
            }
        }
        var bar = new RectangleF(14f, 14f, Width - 30f, 30f);
        using (var path = Gfx.Round(bar, 8))
        using (var br = new LinearGradientBrush(bar, Preset.A, Preset.B, 0f))
            g.FillPath(br, path);
        Gfx.Str(g, Lang.PresetName(Preset.Name), Theme.Small, Theme.Text, new RectangleF(14f, 52f, Width - 28f, 24f), StringAlignment.Near);
    }
}

public class ProxyCard : FlatControl
{
    public readonly ProxyItem Item;
    public bool Active, Selected;
    public event Action<ProxyItem> ToggleClicked, EditClicked, DeleteClicked, SelectClicked;

    private bool _hover;
    private int _hot;

    public ProxyCard(ProxyItem item) { Item = item; }

    private RectangleF ToggleRect { get { return new RectangleF(Width - 16f - 46f, 18f, 46f, 26f); } }
    private RectangleF EditRect { get { return new RectangleF(16f, Height - 34f, 64f, 22f); } }
    private RectangleF DelRect { get { return new RectangleF(88f, Height - 34f, 56f, 22f); } }

    private int Hit(Point p)
    {
        var t = ToggleRect;
        t.Inflate(6f, 6f);
        if (t.Contains(p)) return 1;
        if (EditRect.Contains(p)) return 2;
        if (DelRect.Contains(p)) return 3;
        return 0;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        _hot = 0;
        Cursor = Cursors.Default;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = Hit(e.Location);
        if (h != _hot)
        {
            _hot = h;
            Cursor = h != 0 ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button != MouseButtons.Left) return;
        int h = Hit(e.Location);
        if (h == 1) { if (ToggleClicked != null) ToggleClicked(Item); }
        else if (h == 2) { if (EditClicked != null) EditClicked(Item); }
        else if (h == 3) { if (DeleteClicked != null) DeleteClicked(Item); }
        else { if (SelectClicked != null) SelectClicked(Item); }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Gfx.Smooth(g);
        g.Clear(BackColor);
        if (Width < 140 || Height < 60) return;

        var r = new RectangleF(1f, 1f, Width - 3f, Height - 3f);
        using (var path = Gfx.Round(r, 14))
        {
            using (var b = new SolidBrush(_hover ? Theme.CardHover : Theme.Card)) g.FillPath(b, path);
            if (Active)
            {
                using (var gb = new LinearGradientBrush(r, Theme.A, Theme.B, 0f))
                using (var pen = new Pen(gb, 2f)) g.DrawPath(pen, path);
            }
            else if (Selected)
            {
                using (var pen = new Pen(Color.FromArgb(150, Theme.A), 1.5f)) g.DrawPath(pen, path);
            }
            else
            {
                using (var pen = new Pen(Theme.Border, 1f)) g.DrawPath(pen, path);
            }
        }

        Gfx.Str(g, Item.Name, Theme.Semi, Theme.Text, new RectangleF(16f, 12f, Width - 100f, 26f), StringAlignment.Near);
        Gfx.Str(g, Gfx.Describe(Item), Theme.Small, Theme.Muted, new RectangleF(16f, 40f, Width - 32f, 20f), StringAlignment.Near);
        Gfx.DrawToggle(g, ToggleRect, Active);

        Gfx.Str(g, Lang.T("Изменить", "Edit"), Theme.Small, _hot == 2 ? Theme.Text : Theme.Muted, EditRect, StringAlignment.Near);
        Gfx.Str(g, Lang.T("Удалить", "Delete"), Theme.Small, _hot == 3 ? Color.FromArgb(255, 120, 130) : Theme.Muted, DelRect, StringAlignment.Near);

        if (Active)
            Gfx.Str(g, Lang.T("● подключено", "● connected"), Theme.Small, Theme.A,
                new RectangleF(Width - 16f - 120f, Height - 34f, 120f, 22f), StringAlignment.Far);
    }
}

public class WheelFilter : IMessageFilter
{
    private readonly Func<Point, int, bool> _cb;
    public WheelFilter(Func<Point, int, bool> cb) { _cb = cb; }

    public bool PreFilterMessage(ref Message m)
    {
        if (m.Msg != 0x020A) return false;
        int delta = (short)((m.WParam.ToInt64() >> 16) & 0xFFFF);
        return _cb(Cursor.Position, delta);
    }
}

public class DarkColors : ProfessionalColorTable
{
    public override Color ToolStripDropDownBackground { get { return Theme.Card; } }
    public override Color MenuBorder { get { return Theme.Border; } }
    public override Color MenuItemBorder { get { return Color.Transparent; } }
    public override Color MenuItemSelected { get { return Color.FromArgb(48, 48, 64); } }
    public override Color MenuItemSelectedGradientBegin { get { return Color.FromArgb(48, 48, 64); } }
    public override Color MenuItemSelectedGradientEnd { get { return Color.FromArgb(48, 48, 64); } }
    public override Color MenuItemPressedGradientBegin { get { return Color.FromArgb(48, 48, 64); } }
    public override Color MenuItemPressedGradientEnd { get { return Color.FromArgb(48, 48, 64); } }
    public override Color ImageMarginGradientBegin { get { return Theme.Card; } }
    public override Color ImageMarginGradientMiddle { get { return Theme.Card; } }
    public override Color ImageMarginGradientEnd { get { return Theme.Card; } }
    public override Color SeparatorDark { get { return Theme.Border; } }
    public override Color SeparatorLight { get { return Theme.Border; } }
    public override Color CheckBackground { get { return Theme.Border; } }
    public override Color CheckSelectedBackground { get { return Theme.Border; } }
    public override Color CheckPressedBackground { get { return Theme.Border; } }
}
