using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace MyProxy;

/// <summary>Логотип-глобус, рисуется кодом в цветах темы.</summary>
public static class Logo
{
    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr h);

    public static void Draw(Graphics g, RectangleF r, Color a, Color b)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        float d = Math.Min(r.Width, r.Height);
        var c = new RectangleF(r.X + (r.Width - d) / 2f, r.Y + (r.Height - d) / 2f, d, d);
        float m = d * 0.04f;
        c = new RectangleF(c.X + m, c.Y + m, c.Width - 2f * m, c.Height - 2f * m);

        using (var br = new LinearGradientBrush(c, a, b, 45f))
            g.FillEllipse(br, c);

        float pw = Math.Max(1f, d / 15f);
        var lineColor = Color.FromArgb(150, 12, 12, 18);
        float cx = c.X + c.Width / 2f;
        float cy = c.Y + c.Height / 2f;

        using (var gp = new GraphicsPath())
        using (var pen = new Pen(lineColor, pw))
        {
            gp.AddEllipse(c);
            g.SetClip(gp);

            // экватор и параллели
            g.DrawLine(pen, c.Left, cy, c.Right, cy);
            if (d >= 24f)
            {
                float off = c.Height * 0.27f;
                g.DrawLine(pen, c.Left, cy - off, c.Right, cy - off);
                g.DrawLine(pen, c.Left, cy + off, c.Right, cy + off);
            }

            // меридианы
            g.DrawLine(pen, cx, c.Top, cx, c.Bottom);
            float mw = c.Width * 0.46f;
            g.DrawEllipse(pen, cx - mw / 2f, c.Top, mw, c.Height);

            g.ResetClip();
        }

        // внешний контур
        using (var pen = new Pen(lineColor, pw))
            g.DrawEllipse(pen, c);
    }

    public static Bitmap Render(int size, Color a, Color b)
    {
        var bmp = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            Draw(g, new RectangleF(0, 0, size, size), a, b);
        }
        return bmp;
    }

    public static Icon MakeIcon(Color a, Color b)
    {
        using (var bmp = Render(32, a, b))
        {
            IntPtr h = bmp.GetHicon();
            try
            {
                using (var tmp = Icon.FromHandle(h))
                    return (Icon)tmp.Clone();
            }
            finally
            {
                DestroyIcon(h);
            }
        }
    }
}
