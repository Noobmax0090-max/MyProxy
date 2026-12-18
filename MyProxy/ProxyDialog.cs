using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MyProxy;

public class ProxyDialog : Form
{
    public ProxyItem Result { get; private set; }

    private readonly ProxyItem _initial;
    private TextBox _quick, _name, _host, _port, _user, _pass;
    private ComboBox _type;
    private int _y = 12;

    private class Parsed
    {
        public ProxyType? Type;
        public string Host, Port, User, Pass;
    }

    public ProxyDialog(ProxyItem initial)
    {
        _initial = initial;
        Text = initial == null ? "Новый прокси" : "Редактировать прокси";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(430, 400);
        Font = new Font("Segoe UI", 10f);

        _quick = AddText("Быстрый ввод", "");
        Controls.Add(new Label
        {
            Text = "Вставь строку: ip:port:логин:пароль или socks5://user:pass@host:port",
            Left = 12, Top = _y - 4, Width = 400, Height = 40, ForeColor = Color.Gray
        });
        _y += 44;

        _name = AddText("Название", initial?.Name ?? "");

        Controls.Add(new Label { Text = "Тип", Left = 12, Top = _y + 4, Width = 130 });
        _type = new ComboBox { Left = 150, Top = _y, Width = 260, DropDownStyle = ComboBoxStyle.DropDownList };
        _type.Items.AddRange(new object[] { "SOCKS5", "HTTP", "HTTPS" });
        _type.SelectedIndex = (int)(initial?.Type ?? ProxyType.Socks5);
        Controls.Add(_type);
        _y += 34;

        _host = AddText("Хост / IP", initial?.Host ?? "");
        _port = AddText("Порт", initial != null ? initial.Port.ToString() : "");
        _user = AddText("Логин", initial?.User ?? "");
        _pass = AddText("Пароль", initial?.Pass ?? "");

        var ok = new Button { Text = "Сохранить", Left = 200, Top = _y + 10, Width = 100, Height = 32 };
        var cancel = new Button { Text = "Отмена", Left = 310, Top = _y + 10, Width = 100, Height = 32, DialogResult = DialogResult.Cancel };
        ok.Click += OnOk;
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;

        _quick.TextChanged += (s, e) =>
        {
            var p = Parse(_quick.Text);
            if (p == null) return;
            if (p.Type.HasValue) _type.SelectedIndex = (int)p.Type.Value;
            _host.Text = p.Host;
            _port.Text = p.Port;
            _user.Text = p.User;
            _pass.Text = p.Pass;
        };
    }

    private TextBox AddText(string label, string value)
    {
        Controls.Add(new Label { Text = label, Left = 12, Top = _y + 4, Width = 130 });
        var tb = new TextBox { Left = 150, Top = _y, Width = 260, Text = value };
        Controls.Add(tb);
        _y += 34;
        return tb;
    }

    private void OnOk(object sender, EventArgs e)
    {
        var host = _host.Text.Trim();
        if (host.Length == 0)
        {
            MessageBox.Show("Укажи хост или IP.");
            return;
        }
        if (!int.TryParse(_port.Text.Trim(), out int port) || port < 1 || port > 65535)
        {
            MessageBox.Show("Порт должен быть числом от 1 до 65535.");
            return;
        }
        Result = new ProxyItem
        {
            Id = _initial?.Id ?? Guid.NewGuid().ToString(),
            Name = string.IsNullOrWhiteSpace(_name.Text) ? host + ":" + port : _name.Text.Trim(),
            Type = (ProxyType)_type.SelectedIndex,
            Host = host,
            Port = port,
            User = _user.Text,
            Pass = _pass.Text
        };
        DialogResult = DialogResult.OK;
        Close();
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
