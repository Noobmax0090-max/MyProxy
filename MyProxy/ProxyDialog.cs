using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace MyProxy;

public class ProxyDialog : Form
{
    public ProxyItem Result { get; private set; }

    private readonly ProxyItem _initial;
    private TextBox _quick, _name, _host, _port, _user, _pass;
    private SegmentControl _type;
    private int _y;

    private class Parsed
    {
        public ProxyType? Type;
        public string Host, Port, User, Pass;
    }

    public ProxyDialog(ProxyItem initial)
    {
        _initial = initial;
        Text = initial == null ? Lang.T("Новый прокси", "New proxy") : Lang.T("Редактировать прокси", "Edit proxy");
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        ClientSize = new Size(460, 470);
        BackColor = Theme.Panel;
        ForeColor = Theme.Text;
        Font = Theme.Regular;
        DoubleBuffered = true;
        KeyPreview = true;

        MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) Gfx.Drag(Handle); };

        var title = new Label
        {
            Text = Text, AutoSize = false, Left = 24, Top = 18, Width = 412, Height = 30,
            Font = Theme.Semi, ForeColor = Theme.Text, BackColor = Theme.Panel
        };
        title.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) Gfx.Drag(Handle); };
        Controls.Add(title);

        _y = 60;
        _quick = AddField(Lang.T("Быстрый ввод: ip:port:логин:пароль или socks5://user:pass@host:port",
                                 "Quick input: ip:port:login:pass or socks5://user:pass@host:port"),
                          24, 412, "", false);
        _y += 66;
        _name = AddField(Lang.T("Название", "Name"), 24, 412, initial != null ? initial.Name : "", false);
        _y += 66;

        Controls.Add(new Label
        {
            Text = Lang.T("Тип", "Type"), AutoSize = false, Left = 24, Top = _y, Width = 412, Height = 18,
            ForeColor = Theme.Muted, Font = Theme.Small, BackColor = Theme.Panel
        });
        _type = new SegmentControl(new string[] { "SOCKS5", "HTTP", "HTTPS" })
        {
            Left = 24, Top = _y + 20, Width = 412, Height = 38, BackColor = Theme.Panel,
            Index = (int)(initial != null ? initial.Type : ProxyType.Socks5)
        };
        Controls.Add(_type);
        _y += 66;

        _host = AddField(Lang.T("Хост / IP", "Host / IP"), 24, 290, initial != null ? initial.Host : "", false);
        _port = AddField(Lang.T("Порт", "Port"), 324, 112, initial != null ? initial.Port.ToString() : "", false);
        _y += 66;

        _user = AddField(Lang.T("Логин", "Login"), 24, 201, initial != null ? initial.User : "", false);
        _pass = AddField(Lang.T("Пароль", "Password"), 235, 201, initial != null ? initial.Pass : "", true);
        _y += 70;

        var save = new GradientButton { Text = Lang.T("Сохранить", "Save"), Left = 196, Top = _y, Width = 130, Height = 40, BackColor = Theme.Panel };
        var cancel = new GradientButton { Text = Lang.T("Отмена", "Cancel"), Left = 336, Top = _y, Width = 100, Height = 40, BackColor = Theme.Panel, Secondary = true };
        save.Click += OnOk;
        cancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; };
        Controls.Add(save);
        Controls.Add(cancel);

        KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; DialogResult = DialogResult.Cancel; }
            else if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; OnOk(null, EventArgs.Empty); }
        };

        _quick.TextChanged += (s, e) =>
        {
            var p = Parse(_quick.Text);
            if (p == null) return;
            if (p.Type.HasValue) _type.Index = (int)p.Type.Value;
            _host.Text = p.Host;
            _port.Text = p.Port;
            _user.Text = p.User;
            _pass.Text = p.Pass;
        };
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

    private TextBox AddField(string label, int x, int w, string value, bool pass)
    {
        Controls.Add(new Label
        {
            Text = label, AutoSize = false, Left = x, Top = _y, Width = w, Height = 18,
            ForeColor = Theme.Muted, Font = Theme.Small, BackColor = Theme.Panel
        });
        var box = new RoundedBox { Left = x, Top = _y + 20, Width = w, Height = 38, BackColor = Theme.Panel };
        var tb = new TextBox
        {
            BorderStyle = BorderStyle.None, BackColor = Theme.Card, ForeColor = Theme.Text,
            Font = Theme.Regular, Text = value, Left = 12, Width = w - 24,
            UseSystemPasswordChar = pass
        };
        tb.Top = (box.Height - tb.PreferredHeight) / 2;
        tb.Enter += (s, e) => { box.Highlight = true; box.Invalidate(); };
        tb.Leave += (s, e) => { box.Highlight = false; box.Invalidate(); };
        box.Controls.Add(tb);
        Controls.Add(box);
        return tb;
    }

    private void OnOk(object sender, EventArgs e)
    {
        var host = _host.Text.Trim();
        if (host.Length == 0)
        {
            MessageBox.Show(Lang.T("Укажи хост или IP.", "Enter a host or IP."));
            return;
        }
        int port;
        if (!int.TryParse(_port.Text.Trim(), out port) || port < 1 || port > 65535)
        {
            MessageBox.Show(Lang.T("Порт должен быть числом от 1 до 65535.", "Port must be a number from 1 to 65535."));
            return;
        }
        Result = new ProxyItem
        {
            Id = _initial != null ? _initial.Id : Guid.NewGuid().ToString(),
            Name = string.IsNullOrWhiteSpace(_name.Text) ? host + ":" + port : _name.Text.Trim(),
            Type = (ProxyType)_type.Index,
            Host = host,
            Port = port,
            User = _user.Text,
            Pass = _pass.Text
        };
        DialogResult = DialogResult.OK;
    }

    // host:port | host:port:user:pass | user:pass@host:port, со схемой socks5:// http:// https:// или без
    private static Parsed Parse(string raw)
    {
        var s = raw.Trim().TrimEnd('/');
        if (s.Length == 0) return null;

        ProxyType? type = null;
        foreach (var (prefix, t) in new[]
        {
            ("socks5h://", ProxyType.Socks5), ("socks5://", ProxyType.Socks5),
            ("https://", ProxyType.Https), ("http://", ProxyType.Http)
        })
        {
            if (s.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                type = t;
                s = s.Substring(prefix.Length);
                break;
            }
        }

        string host, port, user, pass;
        int at = s.LastIndexOf('@');
        if (at >= 0)
        {
            var cred = s.Substring(0, at);
            var addr = s.Substring(at + 1);
            int c = cred.IndexOf(':');
            user = c < 0 ? cred : cred.Substring(0, c);
            pass = c < 0 ? "" : cred.Substring(c + 1);
            int pc = addr.LastIndexOf(':');
            if (pc < 0) return null;
            host = addr.Substring(0, pc);
            port = addr.Substring(pc + 1);
        }
        else
        {
            var parts = s.Split(':');
            if (parts.Length < 2) return null;
            host = parts[0];
            port = parts[1];
            user = parts.Length > 2 ? parts[2] : "";
            pass = parts.Length > 3 ? string.Join(":", parts.Skip(3)) : "";
        }

        if (host.Length == 0 || !int.TryParse(port, out _)) return null;
        return new Parsed { Type = type, Host = host, Port = port, User = user, Pass = pass };
    }
}
