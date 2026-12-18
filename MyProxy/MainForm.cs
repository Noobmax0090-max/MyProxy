using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MyProxy;

public class MainForm : Form
{
    private readonly AppData _data = Store.Load();
    private readonly Tunnel _tun = new Tunnel();
    private readonly NotifyIcon _tray;
    private readonly ContextMenuStrip _menu = new ContextMenuStrip();
    private readonly ListBox _list = new ListBox();
    private readonly Label _status = new Label();
    private Button _btnOn, _btnOff;
    private string _activeId;
    private bool _busy;
    private bool _exit;
    private bool _hintShown;

    public MainForm()
    {
        Text = "My Proxy";
        ClientSize = new Size(640, 420);
        MinimumSize = new Size(600, 340);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10f);
        Icon = SystemIcons.Shield;

        _status.Dock = DockStyle.Top;
        _status.Height = 44;
        _status.TextAlign = ContentAlignment.MiddleLeft;
        _status.Padding = new Padding(8, 0, 0, 0);
        _status.Font = new Font("Segoe UI", 12f, FontStyle.Bold);

        _list.Dock = DockStyle.Fill;
        _list.IntegralHeight = false;
        _list.DoubleClick += (s, e) => ConnectSelected();

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            AutoSize = true,
            Padding = new Padding(6)
        };

        Button Mk(string text, EventHandler h)
        {
            var b = new Button
            {
                Text = text,
                AutoSize = true,
                Padding = new Padding(8, 2, 8, 2),
                Margin = new Padding(4)
            };
            b.Click += h;
            buttons.Controls.Add(b);
            return b;
        }

        _btnOn = Mk("Подключить", (s, e) => ConnectSelected());
        _btnOff = Mk("Отключить", async (s, e) => await DisconnectAsync());
        Mk("Добавить", (s, e) => AddProxy());
        Mk("Изменить", (s, e) => EditProxy());
        Mk("Удалить", (s, e) => DeleteProxy());
        Mk("Лог", (s, e) => OpenLog());

        // порядок важен: Fill первым, потом Bottom и Top
        Controls.Add(_list);
        Controls.Add(buttons);
        Controls.Add(_status);

        _menu.Opening += (s, e) => RebuildMenu();
        _tray = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "My Proxy",
            Visible = true,
            ContextMenuStrip = _menu
        };
        _tray.DoubleClick += (s, e) => ShowMain();

        _tun.Died += OnDied;
        Tunnel.KillStale();
        UpdateUi();
    }

    // ---------- состояние ----------

    private static string Trunc(string s, int n) => s.Length <= n ? s : s.Substring(0, n);

    private void UpdateUi()
    {
        bool on = _tun.Running && _activeId != null;
        var active = _data.Proxies.FirstOrDefault(p => p.Id == _activeId);

        _status.Text = on && active != null ? "● Подключено: " + active.Name : "○ Отключено";
        _status.ForeColor = on ? Color.ForestGreen : Color.Gray;
        _btnOff.Enabled = on && !_busy;
        _btnOn.Enabled = !_busy;

        _tray.Icon = on ? SystemIcons.Shield : SystemIcons.Application;
        _tray.Text = Trunc(on && active != null ? "My Proxy: " + active.Name : "My Proxy: отключено", 60);

        int sel = _list.SelectedIndex;
        if (sel < 0) sel = _data.Proxies.FindIndex(p => p.Id == _data.SelectedId);
        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (var p in _data.Proxies)
            _list.Items.Add((on && p.Id == _activeId ? "● " : "    ") + p);
        if (sel >= 0 && sel < _list.Items.Count) _list.SelectedIndex = sel;
        _list.EndUpdate();
    }

    private void OnDied()
    {
        if (IsDisposed || !IsHandleCreated) return;
        BeginInvoke(new Action(() =>
        {
            _activeId = null;
            UpdateUi();
            _tray.ShowBalloonTip(4000, "My Proxy",
                "Туннель неожиданно остановился. Нажми «Лог» в окне программы.", ToolTipIcon.Warning);
        }));
    }

    // ---------- подключение ----------

    private async void Connect(ProxyItem p)
    {
        if (_busy) return;
        _busy = true;
        _status.Text = "Подключение…";
        _status.ForeColor = Color.DarkOrange;
        _btnOn.Enabled = false;
        _btnOff.Enabled = false;

        string err;
        try { err = await Task.Run(() => _tun.Start(p)); }
        catch (Exception ex) { err = ex.Message; }

        _busy = false;
        if (err == null)
        {
            _activeId = p.Id;
            _data.SelectedId = p.Id;
            Store.Save(_data);
        }
        else
        {
            _activeId = null;
            MessageBox.Show(err, "My Proxy", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        UpdateUi();
    }

    private async Task DisconnectAsync()
    {
        if (_busy) return;
        _busy = true;
        await Task.Run(() => _tun.Stop());
        _busy = false;
        _activeId = null;
        UpdateUi();
    }

    private void ConnectSelected()
    {
        int i = _list.SelectedIndex;
        if (i < 0 || i >= _data.Proxies.Count)
        {
            MessageBox.Show("Выбери прокси в списке или добавь новый.");
            return;
        }
        Connect(_data.Proxies[i]);
    }

    // ---------- список ----------

    private void AddProxy()
    {
        using var dlg = new ProxyDialog(null);
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        _data.Proxies.Add(dlg.Result);
        if (_data.SelectedId == null) _data.SelectedId = dlg.Result.Id;
        Store.Save(_data);
        UpdateUi();
    }

    private void EditProxy()
    {
        int i = _list.SelectedIndex;
        if (i < 0 || i >= _data.Proxies.Count) return;
        var old = _data.Proxies[i];
        using var dlg = new ProxyDialog(old);
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        _data.Proxies[i] = dlg.Result;
        Store.Save(_data);
        bool wasActive = _tun.Running && _activeId == old.Id;
        UpdateUi();
        if (wasActive) Connect(dlg.Result);
    }

    private async void DeleteProxy()
    {
        int i = _list.SelectedIndex;
        if (i < 0 || i >= _data.Proxies.Count) return;
        var p = _data.Proxies[i];
        if (MessageBox.Show("Удалить «" + p.Name + "»?", "My Proxy",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        if (_tun.Running && _activeId == p.Id) await DisconnectAsync();
        _data.Proxies.RemoveAt(i);
        if (_data.SelectedId == p.Id) _data.SelectedId = _data.Proxies.FirstOrDefault()?.Id;
        Store.Save(_data);
        UpdateUi();
    }

    private void OpenLog()
    {
        if (!File.Exists(Tunnel.LogFile))
        {
            MessageBox.Show("Лога пока нет (или в нём не было ошибок).");
            return;
        }
        Process.Start(new ProcessStartInfo("notepad.exe", "\"" + Tunnel.LogFile + "\"") { UseShellExecute = true });
    }

    // ---------- трей ----------

    private void RebuildMenu()
    {
        _menu.Items.Clear();
        bool on = _tun.Running && _activeId != null;
        var active = _data.Proxies.FirstOrDefault(p => p.Id == _activeId);

        _menu.Items.Add(new ToolStripMenuItem(on && active != null ? "Включён: " + active.Name : "Отключено") { Enabled = false });
        _menu.Items.Add(new ToolStripSeparator());

        foreach (var p in _data.Proxies)
        {
            var proxy = p;
            var it = new ToolStripMenuItem(p.Name) { Checked = on && p.Id == _activeId };
            it.Click += (s, e) => Connect(proxy);
            _menu.Items.Add(it);
        }
        if (_data.Proxies.Count > 0) _menu.Items.Add(new ToolStripSeparator());

        var off = new ToolStripMenuItem("Отключить") { Enabled = on };
        off.Click += async (s, e) => await DisconnectAsync();
        _menu.Items.Add(off);

        var open = new ToolStripMenuItem("Открыть окно");
        open.Click += (s, e) => ShowMain();
        _menu.Items.Add(open);

        var exit = new ToolStripMenuItem("Выход");
        exit.Click += (s, e) => { _exit = true; Close(); };
        _menu.Items.Add(exit);
    }

    private void ShowMain()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    // ---------- закрытие ----------

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!_exit && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            if (!_hintShown)
            {
                _hintShown = true;
                _tray.ShowBalloonTip(2500, "My Proxy",
                    "Работаю в трее. Правый клик по значку — меню.", ToolTipIcon.Info);
            }
        }
        base.OnFormClosing(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _tun.Stop();
        _tray.Visible = false;
        _tray.Dispose();
        base.OnFormClosed(e);
    }
}
