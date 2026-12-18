using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using QRCoder;

namespace MyProxy;

public class QrDialog : Form
{
    private bool[,] _m;
    private readonly BufferedPanel _qr;

    public QrDialog()
    {
        Text = "Telegram";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        ClientSize = new Size(380, 540);
        BackColor = Theme.Panel;
        ForeColor = Theme.Text;
        Font = Theme.Regular;
        DoubleBuffered = true;
        KeyPreview = true;

        MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) Gfx.Drag(Handle); };
        KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; DialogResult = DialogResult.Cancel; }
        };

        BuildMatrix();

        var title = new Label
        {
            Text = Lang.T("QR-код Telegram", "Telegram QR code"),
            AutoSize = false, Left = 24, Top = 18, Width = 332, Height = 30,
            Font = Theme.Semi, ForeColor = Theme.Text, BackColor = Theme.Panel
        };
        title.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) Gfx.Drag(Handle); };

        var sub = new Label
        {
            Text = Lang.T("Наведи камеру телефона на код, чтобы открыть мой профиль в Telegram.",
                          "Point your phone camera at the code to open my Telegram profile."),
            AutoSize = false, Left = 24, Top = 52, Width = 332, Height = 40,
            Font = Theme.Small, ForeColor = Theme.Muted, BackColor = Theme.Panel
        };

        _qr = new BufferedPanel { Left = 50, Top = 100, Width = 280, Height = 280, BackColor = Theme.Panel };
        _qr.Paint += PaintQr;

        var tag = new Label
        {
            Text = Donate.Tag, AutoSize = false, Left = 24, Top = 390, Width = 332, Height = 28,
            Font = Theme.Semi, ForeColor = Theme.Text, BackColor = Theme.Panel,
            TextAlign = ContentAlignment.MiddleCenter
        };

        var open = new GradientButton
        {
            Text = Lang.T("Открыть в Telegram", "Open in Telegram"),
            Left = 24, Top = 432, Width = 332, Height = 42, BackColor = Theme.Panel
        };
        open.Click += (s, e) => Donate.Open();

        var close = new GradientButton
        {
            Text = Lang.T("Закрыть", "Close"),
            Left = 24, Top = 482, Width = 332, Height = 40, BackColor = Theme.Panel, Secondary = true
        };
        close.Click += (s, e) => { DialogResult = DialogResult.Cancel; };

        Controls.Add(title);
        Controls.Add(sub);
        Controls.Add(_qr);
        Controls.Add(tag);
        Controls.Add(open);
        Controls.Add(close);
    }

    private void BuildMatrix()
    {
        try
        {
            using (var gen = new QRCodeGenerator())
            using (var data = gen.CreateQrCode(Donate.Url, QRCodeGenerator.ECCLevel.M))
            {
                var mm = data.ModuleMatrix;
                int n = mm.Count;
                var res = new bool[n, n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                        res[y, x] = mm[y][x];
                _m = res;
            }
        }
        catch
        {
            _m = null;
        }
    }

    private void PaintQr(object sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        Gfx.Smooth(g);
        g.Clear(Theme.Panel);

        var card = new RectangleF(0f, 0f, _qr.Width - 1f, _qr.Height - 1f);
        using (var path = Gfx.Round(card, 18))
        using (var b = new SolidBrush(Color.White))
            g.FillPath(b, path);

        if (_m == null)
        {
            Gfx.Str(g, Donate.Url, Theme.Small, Color.Black, card, StringAlignment.Center);
            return;
        }

        int n = _m.GetLength(0);
        int pad = 6;
        int cell = Math.Max(1, (Math.Min(_qr.Width, _qr.Height) - pad * 2) / n);
        int total = cell * n;
        int x0 = (_qr.Width - total) / 2;
        int y0 = (_qr.Height - total) / 2;

        g.SmoothingMode = SmoothingMode.None;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        using (var br = new SolidBrush(Color.Black))
        {
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    if (_m[y, x])
                        g.FillRectangle(br, x0 + x * cell, y0 + y * cell, cell, cell);
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Gfx.RoundWindow(Handle);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using (var pen = new Pen(Theme.Border, 1f))
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        using (var gb = new LinearGradientBrush(new RectangleF(0, 0, Width, 3), Theme.A, Theme.B, 0f))
            e.Graphics.FillRectangle(gb, 0, 0, Width, 3);
    }
}
