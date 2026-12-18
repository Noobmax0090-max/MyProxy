using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MyProxy;

public class MainForm : Form
{
    private readonly AppData _data = Store.Load();
    private readonly Tunnel _tun = new Tunnel();
    private readonly ContextMenuStrip _menu = new ContextMenuStrip();
    private readonly List<ProxyCard> _cards = new List<ProxyCard>();
    private readonly List<SwatchButton> _swatches = new List<SwatchButton>();

    private NotifyIcon _tray;
    private Icon _iconOn, _iconOff;
    private string _activeId;
    private bool _busy, _exit, _hintShown;
    private WheelFilter _wheel;

    // каркас
    private Panel _sidebar, _content;
    private BufferedPanel _top;
    private RoundedBox _searchBox;
    private TextBox _search;
    private GradientButton _btnAdd;
    private NavButton _navProxies, _navLog, _navTheme;
    private Panel[] _pages;

    // страница «Прокси»
    private BufferedPanel _pgProxies, _hero;
    private GradientButton _heroBtn;
    private Panel _host, _inner;
    private Label _empty;

    // страница «Лог»
    private BufferedPanel _pgLog;
    private TextBox _logBox;
    private System.Windows.Forms.Timer _logTimer;

    // страница «Тема»
    private BufferedPanel _pgTheme;

    private bool IsOn { get { return _tun.Running && _activeId != null; } }

    public MainForm()
    {
        if (_data.ThemeIndex < 0 && _data.CustomA != 0)
        {
            Theme.A = Color.FromArgb(_data.CustomA);
            Theme.B = Color.FromArgb(_data.CustomB);
        }
        else
        {
            Theme.Apply(_data.ThemeIndex);
        }
        BuildIcons();

        Text = "My Proxy";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1000, 640);
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        Font = Theme.Regular;
        DoubleBuffered = true;
        Icon = _iconOff;

        BuildSidebar();
        BuildContent();
        Controls.Add(_content);   // Fill первым
        Controls.Add(_sidebar);

        BuildTray();

        _wheel = new WheelFilter(OnWheel);
        Application.AddMessageFilter(_wheel);

        _tun.Died += OnDied;
        Tunnel.KillStale();

        ShowPage(0);
        RebuildCards();
        UpdateUi();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Gfx.RoundWindow(Handle);
    }

    // ---------- иконки ----------

    private void BuildIcons()
    {
        _iconOn = MakeIcon(true);
        _iconOff = MakeIcon(false);
    }

    private static Icon MakeIcon(bool on)
    {
        using (var bmp = new Bitmap(32, 32))
        {
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                var r = new RectangleF(1f, 1f, 30f, 30f);
                using (var path = Gfx.Round(r, 9))
                {
                    if (on)
                    {
                        using (var br = new LinearGradientBrush(r, Theme.A, Theme.B, 45f)) g.FillPath(br, path);
                    }
                    else
                    {
                        using (var br = new SolidBrush(Color.FromArgb(90, 90, 105))) g.FillPath(br, path);
                    }
                }
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                using (var f = new Font("Segoe UI", 13f, FontStyle.Bold))
                using (var tb = new SolidBrush(Color.FromArgb(14, 14, 18)))
                using (var fmt = new StringFormat { Alignment = StringAlignment.Center })
                    g.DrawString("P", f, tb, new RectangleF(0, 3, 32, 28), fmt);
            }
            return Icon.FromHandle(bmp.GetHicon());
        }
    }

    // ---------- каркас ----------

    private void BuildSidebar()
    {
        _sidebar = new BufferedPanel { Dock = DockStyle.Left, Width = 220, BackColor = Theme.Panel };

        var logo = new BufferedPanel { Left = 0, Top = 0, Width = 220, Height = 84, BackColor = Theme.Panel };
        logo.Paint += PaintLogo;
        logo.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) Gfx.Drag(Handle); };

        _navProxies = new NavButton { Text = "Прокси", Left = 12, Top = 122, Width = 196, Height = 40, BackColor = Theme.Panel };
        _navLog = new NavButton { Text = "Лог", Left = 12, Top = 168, Width = 196, Height = 40, BackColor = Theme.Panel };
        _navTheme = new NavButton { Text = "Тема", Left = 12, Top = 264, Width = 196, Height = 40, BackColor = Theme.Panel };
        _navProxies.Click += (s, e) => ShowPage(0);
        _navLog.Click += (s, e) => ShowPage(1);
        _navTheme.Click += (s, e) => ShowPage(2);

        _sidebar.Controls.Add(logo);
        _sidebar.Controls.Add(SideLabel("ГЛАВНОЕ", 100));
        _sidebar.Controls.Add(_navProxies);
        _sidebar.Controls.Add(_navLog);
        _sidebar.Controls.Add(SideLabel("ДРУГОЕ", 242));
        _sidebar.Controls.Add(_navTheme);
        _sidebar.Controls.Add(new Label
        {
            Text = "sing-box 1.10.7", Dock = DockStyle.Bottom, Height = 36,
            TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(24, 0, 0, 0),
            ForeColor = Theme.Muted, Font = Theme.Tiny, BackColor = Theme.Panel
        });
    }

    private static Label SideLabel(string text, int top)
    {
        return new Label
        {
            Text = text, AutoSize = false, Left = 24, Top = top, Width = 170, Height = 18,
            Font = Theme.Tiny, ForeColor = Theme.Muted, BackColor = Theme.Panel
        };
    }

    private void PaintLogo(object s, PaintEventArgs e)
    {
        var g = e.Graphics;
        Gfx.Smooth(g);
        g.Clear(Theme.Panel);
        using (var br = new LinearGradientBrush(new RectangleF(20, 16, 70, 40), Theme.A, Theme.B, 0f))
            g.DrawString("MP", Theme.Logo, br, 20f, 16f);
        using (var mb = new SolidBrush(Theme.Muted))
            g.DrawString("proxy client", Theme.Tiny, mb, 24f, 58f);
    }

    private void BuildContent()
    {
        _content = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg };

        BuildProxiesPage();
        BuildLogPage();
        BuildThemePage();
        _pages = new Panel[] { _pgProxies, _pgLog, _pgTheme };

        // верхняя панель
        _top = new BufferedPanel { Dock = DockStyle.Top, Height = 68, BackColor = Theme.Bg };
        _top.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) Gfx.Drag(Handle); };

        _searchBox = new RoundedBox { Left = 24, Top = 16, Width = 340, Height = 38, BackColor = Theme.Bg };
        _search = new TextBox
        {
            BorderStyle = BorderStyle.None, BackColor = Theme.Card, ForeColor = Theme.Text,
            Font = Theme.Regular, Left = 14, Width = 312, PlaceholderText = "Поиск прокси…"
        };
        _search.Top = (_searchBox.Height - _search.PreferredHeight) / 2;
        _search.Enter += (s, e) => { _searchBox.Highlight = true; _searchBox.Invalidate(); };
        _search.Leave += (s, e) => { _searchBox.Highlight = false; _searchBox.Invalidate(); };
        _search.TextChanged += (s, e) => RebuildCards();
        _searchBox.Controls.Add(_search);

        _btnAdd = new GradientButton { Text = "+  Добавить", Width = 130, Height = 38, Top = 16, BackColor = Theme.Bg };
        _btnAdd.Click += (s, e) => AddProxy();

        var btnMin = new CaptionButton { Width = 46, Height = 34, Top = 0, BackColor = Theme.Bg };
        var btnClose = new CaptionButton { Width = 46, Height = 34, Top = 0, BackColor = Theme.Bg, IsClose = true };
        btnMin.Click += (s, e) => { WindowState = FormWindowState.Minimized; };
        btnClose.Click += (s, e) => { Close(); };

        _top.Controls.Add(_searchBox);
        _top.Controls.Add(_btnAdd);
        _top.Controls.Add(btnMin);
        _top.Controls.Add(btnClose);
        _top.Resize += (s, e) =>
        {
            btnClose.Left = _top.Width - 46;
            btnMin.Left = _top.Width - 92;
            _btnAdd.Left = _top.Width - 92 - 16 - _btnAdd.Width;
        };

        _content.Controls.Add(_pgProxies);
        _content.Controls.Add(_pgLog);
        _content.Controls.Add(_pgTheme);
        _content.Controls.Add(_top);   // Top последним
    }

    private void ShowPage(int i)
    {
        for (int k = 0; k < _pages.Length; k++) _pages[k].Visible = (k == i);
        _navProxies.Active = i == 0;
        _navLog.Active = i == 1;
        _navTheme.Active = i == 2;
        _searchBox.Visible = i == 0;
        _btnAdd.Visible = i == 0;
        if (i == 1) RefreshLog();
        _logTimer.Enabled = i == 1;
    }

    // ---------- страница «Прокси» ----------

    private void BuildProxiesPage()
    {
        _pgProxies = new BufferedPanel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Padding = new Padding(24, 0, 24, 16) };

        _hero = new BufferedPanel { Dock = DockStyle.Top, Height = 104, BackColor = Theme.Bg };
        _hero.Paint += PaintHero;
        _heroBtn = new GradientButton { Text = "Подключить", Width = 180, Height = 46, BackColor = Theme.Card };
        _heroBtn.Click += async (s, e) =>
        {
            if (_busy) return;
            if (IsOn) await DisconnectAsync();
            else ConnectSelected();
        };
        _hero.Controls.Add(_heroBtn);
        _hero.Resize += (s, e) => _heroBtn.SetBounds(_hero.Width - 24 - 180, (_hero.Height - 46) / 2, 180, 46);

        var gap = new Panel { Dock = DockStyle.Top, Height = 16, BackColor = Theme.Bg };

        _host = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg };
        _inner = new Panel { Left = 0, Top = 0, Width = 100, Height = 10, BackColor = Theme.Bg };
        _empty = new Label
        {
            AutoSize = true, Left = 2, Top = 8, ForeColor = Theme.Muted, BackColor = Theme.Bg,
            Font = Theme.Regular, Text = ""
        };
        _host.Controls.Add(_empty);
        _host.Controls.Add(_inner);
        _host.Resize += (s, e) => LayoutCards();

        _pgProxies.Controls.Add(_host);   // Fill первым
        _pgProxies.Controls.Add(gap);
        _pgProxies.Controls.Add(_hero);
    }

    private void PaintHero(object s, PaintEventArgs e)
    {
        var g = e.Graphics;
        Gfx.Smooth(g);
        g.Clear(Theme.Bg);
        if (_hero.Width < 60 || _hero.Height < 40) return;

        bool on = IsOn;
        var active = _data.Proxies.FirstOrDefault(p => p.Id == _activeId);
        var sel = _data.Proxies.FirstOrDefault(p => p.Id == _data.SelectedId);

        var r = new RectangleF(1f, 1f, _hero.Width - 3f, _hero.Height - 3f);
        using (var path = Gfx.Round(r, 16))
        {
            using (var b = new SolidBrush(Theme.Card)) g.FillPath(b, path);
            if (on)
            {
                using (var gb = new LinearGradientBrush(r, Theme.A, Theme.B, 0f))
                using (var pen = new Pen(gb, 2f)) g.DrawPath(pen, path);
            }
            else
            {
                using (var pen = new Pen(Theme.Border, 1f)) g.DrawPath(pen, path);
            }
        }

        string title = _busy ? "Подключение…" : on ? "Подключено" : "Отключено";
        Brush tb;
        if (on) tb = new LinearGradientBrush(new RectangleF(26, 20, 260, 36), Theme.A, Theme.B, 0f);
        else tb = new SolidBrush(_busy ? Theme.Text : Theme.Muted);
        using (tb) g.DrawString(title, Theme.Big, tb, 26f, 20f);

        string sub;
        if (on && active != null) sub = active.Name + "   ·   " + Gfx.Describe(active);
        else if (sel != null) sub = "Выбрано: " + sel.Name;
        else sub = "Добавь прокси и выбери его в списке ниже";
        Gfx.Str(g, sub, Theme.Regular, Theme.Muted,
            new RectangleF(26f, 62f, Math.Max(10f, _hero.Width - 26f - 220f), 26f), StringAlignment.Near);
    }

    private void RebuildCards()
    {
        _inner.SuspendLayout();
        foreach (var c in _cards)
        {
            _inner.Controls.Remove(c);
            c.Dispose();
        }
        _cards.Clear();

        string q = _search.Text.Trim();
        foreach (var p in _data.Proxies)
        {
            if (q.Length > 0 &&
                !(p.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                  p.Host.Contains(q, StringComparison.OrdinalIgnoreCase)))
                continue;

            var card = new ProxyCard(p) { BackColor = Theme.Bg };
            card.SelectClicked += OnCardSelect;
            card.ToggleClicked += OnToggle;
            card.EditClicked += EditProxy;
            card.DeleteClicked += DeleteProxy;
            _cards.Add(card);
            _inner.Controls.Add(card);
        }
        _inner.ResumeLayout();

        _empty.Visible = _cards.Count == 0;
        _empty.Text = _data.Proxies.Count == 0
            ? "Пока пусто. Нажми «Добавить» и вставь строку от продавца."
            : "Ничего не найдено.";
        LayoutCards();
        UpdateCards();
    }

    private void RebuildSoon()
    {
        if (IsHandleCreated) BeginInvoke(new Action(RebuildCards));
        else RebuildCards();
    }

    private void LayoutCards()
    {
        int w = _host.ClientSize.Width;
        if (w < 50) return;
        int gap = 16, ch = 100;
        int cols = w >= 640 ? 2 : 1;
        int cw = (w - gap * (cols - 1)) / cols;
        for (int i = 0; i < _cards.Count; i++)
            _cards[i].SetBounds((i % cols) * (cw + gap), (i / cols) * (ch + gap), cw, ch);
        int rows = (_cards.Count + cols - 1) / cols;
        int h = Math.Max(1, rows * (ch + gap));
        _inner.SetBounds(0, _inner.Top, w, h);
        ClampInner(_inner.Top);
    }

    private void ClampInner(int top)
    {
        int min = Math.Min(0, _host.ClientSize.Height - _inner.Height);
        _inner.Top = Math.Max(min, Math.Min(0, top));
    }

    private bool OnWheel(Point pos, int delta)
    {
        if (ActiveForm != this) return false;
        if (!_pgProxies.Visible) return false;
        var rect = _host.RectangleToScreen(_host.ClientRectangle);
        if (!rect.Contains(pos)) return false;
        int steps = Math.Max(1, Math.Abs(delta) / 120);
        ClampInner(_inner.Top + (delta > 0 ? 1 : -1) * 70 * steps);
        return true;
    }

    private void UpdateCards()
    {
        bool on = IsOn;
        foreach (var c in _cards)
        {
            c.Active = on && c.Item.Id == _activeId;
            c.Selected = c.Item.Id == _data.SelectedId;
            c.Invalidate();
        }
    }

    private void OnCardSelect(ProxyItem p)
    {
        _data.SelectedId = p.Id;
        Store.Save(_data);
        UpdateUi();
    }

    private async void OnToggle(ProxyItem p)
    {
        if (_busy) return;
        if (_tun.Running && _activeId == p.Id) await DisconnectAsync();
        else Connect(p);
    }

    // ---------- страница «Лог» ----------

    private void BuildLogPage()
    {
        _pgLog = new BufferedPanel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Padding = new Padding(24, 0, 24, 16) };

        var box = new RoundedBox { Dock = DockStyle.Fill, BackColor = Theme.Bg, Padding = new Padding(14) };
        _logBox = new TextBox
        {
            Multiline = true, ReadOnly = true, BorderStyle = BorderStyle.None,
            BackColor = Theme.Card, ForeColor = Theme.Text, Font = new Font("Consolas", 9.5f),
            ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill
        };
        _logBox.HandleCreated += (s, e) => Gfx.DarkScroll(_logBox.Handle);
        box.Controls.Add(_logBox);

        var sub = new Label
        {
            Text = "Здесь видно, что пишет sing-box. Если подключение не работает, смотри сюда.",
            Dock = DockStyle.Top, Height = 28, ForeColor = Theme.Muted, BackColor = Theme.Bg,
            TextAlign = ContentAlignment.MiddleLeft
        };
        var title = new Label
        {
            Text = "Лог", Dock = DockStyle.Top, Height = 38, Font = Theme.Semi,
            ForeColor = Theme.Text, BackColor = Theme.Bg, TextAlign = ContentAlignment.MiddleLeft
        };

        _pgLog.Controls.Add(box);
        _pgLog.Controls.Add(sub);
        _pgLog.Controls.Add(title);

        _logTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        _logTimer.Tick += (s, e) => RefreshLog();
    }

    private static string ReadLog()
    {
        try
        {
            if (!File.Exists(Tunnel.LogFile)) return "Лога пока нет.";
            using (var fs = new FileStream(Tunnel.LogFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var sr = new StreamReader(fs))
            {
                var t = sr.ReadToEnd();
                return t.Length == 0 ? "Лог пуст (ошибок не было)." : t;
            }
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    private void RefreshLog()
    {
        var t = ReadLog();
        if (t == _logBox.Text) return;
        _logBox.Text = t;
        _logBox.SelectionStart = _logBox.TextLength;
        _logBox.ScrollToCaret();
    }

    // ---------- страница «Тема» ----------

    private void BuildThemePage()
    {
        _pgTheme = new BufferedPanel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Padding = new Padding(24, 0, 24, 16) };

        var holder = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg };
        for (int i = 0; i < Theme.Presets.Length; i++)
        {
            int idx = i;
            var sw = new SwatchButton(Theme.Presets[i])
            {
                Left = (i % 4) * 186, Top = (i / 4) * 106, Width = 170, Height = 90,
                BackColor = Theme.Bg, Selected = (i == _data.ThemeIndex)
            };
            sw.Click += (s, e) => ApplyPreset(idx);
            _swatches.Add(sw);
            holder.Controls.Add(sw);
        }

        var b1 = new GradientButton { Text = "Первый цвет", Left = 0, Top = 240, Width = 170, Height = 40, BackColor = Theme.Bg, Secondary = true };
        var b2 = new GradientButton { Text = "Второй цвет", Left = 186, Top = 240, Width = 170, Height = 40, BackColor = Theme.Bg, Secondary = true };
        b1.Click += (s, e) => PickColor(true);
        b2.Click += (s, e) => PickColor(false);
        holder.Controls.Add(b1);
        holder.Controls.Add(b2);

        var sub = new Label
        {
            Text = "Градиент акцента. Применяется сразу и запоминается.",
            Dock = DockStyle.Top, Height = 28, ForeColor = Theme.Muted, BackColor = Theme.Bg,
            TextAlign = ContentAlignment.MiddleLeft
        };
        var title = new Label
        {
            Text = "Тема", Dock = DockStyle.Top, Height = 38, Font = Theme.Semi,
            ForeColor = Theme.Text, BackColor = Theme.Bg, TextAlign = ContentAlignment.MiddleLeft
        };

        _pgTheme.Controls.Add(holder);
        _pgTheme.Controls.Add(sub);
        _pgTheme.Controls.Add(title);
    }

    private void ApplyPreset(int i)
    {
        Theme.Apply(i);
        _data.ThemeIndex = i;
        Store.Save(_data);
        RefreshTheme();
    }

    private void PickColor(bool first)
    {
        using (var dlg = new ColorDialog { FullOpen = true, Color = first ? Theme.A : Theme.B })
        {
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            if (first) Theme.A = dlg.Color; else Theme.B = dlg.Color;
            _data.ThemeIndex = -1;
            _data.CustomA = Theme.A.ToArgb();
            _data.CustomB = Theme.B.ToArgb();
            Store.Save(_data);
            RefreshTheme();
        }
    }

    private void RefreshTheme()
    {
        BuildIcons();
        for (int i = 0; i < _swatches.Count; i++) _swatches[i].Selected = (i == _data.ThemeIndex);
        Invalidate(true);
        UpdateUi();
    }

    // ---------- трей ----------

    private void BuildTray()
    {
        _menu.Renderer = new ToolStripProfessionalRenderer(new DarkColors());
        _menu.BackColor = Theme.Card;
        _menu.ForeColor = Theme.Text;
        _menu.Opening += (s, e) => RebuildMenu();

        _tray = new NotifyIcon
        {
            Icon = _iconOff,
            Text = "My Proxy",
            Visible = true,
            ContextMenuStrip = _menu
        };
        _tray.DoubleClick += (s, e) => ShowMain();
    }

    private void RebuildMenu()
    {
        _menu.Items.Clear();
        bool on = IsOn;
        var active = _data.Proxies.FirstOrDefault(p => p.Id == _activeId);

        _menu.Items.Add(new ToolStripMenuItem(on && active != null ? "Включён: " + active.Name : "Отключено") { Enabled = false });
        _menu.Items.Add(new ToolStripSeparator());

        foreach (var p in _data.Proxies)
        {
            var proxy = p;
            var it = new ToolStripMenuItem(p.Name) { Checked = on && p.Id == _activeId, ForeColor = Theme.Text };
            it.Click += (s, e) => Connect(proxy);
            _menu.Items.Add(it);
        }
        if (_data.Proxies.Count > 0) _menu.Items.Add(new ToolStripSeparator());

        var off = new ToolStripMenuItem("Отключить") { Enabled = on, ForeColor = Theme.Text };
        off.Click += async (s, e) => await DisconnectAsync();
        _menu.Items.Add(off);

        var open = new ToolStripMenuItem("Открыть окно") { ForeColor = Theme.Text };
        open.Click += (s, e) => ShowMain();
        _menu.Items.Add(open);

        var exit = new ToolStripMenuItem("Выход") { ForeColor = Theme.Text };
        exit.Click += (s, e) => { _exit = true; Close(); };
        _menu.Items.Add(exit);
    }

    private void ShowMain()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    // ---------- состояние ----------

    private static string Trunc(string s, int n) { return s.Length <= n ? s : s.Substring(0, n); }

    private void UpdateUi()
    {
        bool on = IsOn;
        var active = _data.Proxies.FirstOrDefault(p => p.Id == _activeId);

        _heroBtn.Text = _busy ? "Подождите…" : on ? "Отключить" : "Подключить";
        _heroBtn.Enabled = !_busy && (on || _data.Proxies.Count > 0);
        _hero.Invalidate();

        _tray.Icon = on ? _iconOn : _iconOff;
        _tray.Text = Trunc(on && active != null ? "My Proxy: " + active.Name : "My Proxy: отключено", 60);

        UpdateCards();
    }

    private void OnDied()
    {
        if (IsDisposed || !IsHandleCreated) return;
        BeginInvoke(new Action(() =>
        {
            _activeId = null;
            UpdateUi();
            _tray.ShowBalloonTip(4000, "My Proxy",
                "Туннель неожиданно остановился. Смотри раздел «Лог».", ToolTipIcon.Warning);
        }));
    }

    // ---------- подключение ----------

    private async void Connect(ProxyItem p)
    {
        if (_busy) return;
        _busy = true;
        _data.SelectedId = p.Id;
        UpdateUi();

        string err;
        try { err = await Task.Run(() => _tun.Start(p)); }
        catch (Exception ex) { err = ex.Message; }

        _busy = false;
        if (err == null)
        {
            _activeId = p.Id;
            _data.SelectedId = p.Id;
            Store.Save(_data);
            UpdateUi();
        }
        else
        {
            _activeId = null;
            UpdateUi();
            MessageBox.Show(err, "My Proxy", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task DisconnectAsync()
    {
        if (_busy) return;
        _busy = true;
        UpdateUi();
        await Task.Run(() => _tun.Stop());
        _busy = false;
        _activeId = null;
        UpdateUi();
    }

    private void ConnectSelected()
    {
        var p = _data.Proxies.FirstOrDefault(x => x.Id == _data.SelectedId) ?? _data.Proxies.FirstOrDefault();
        if (p == null)
        {
            MessageBox.Show("Сначала добавь прокси.");
            return;
        }
        Connect(p);
    }

    // ---------- список ----------

    private void AddProxy()
    {
        using (var dlg = new ProxyDialog(null))
        {
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            _data.Proxies.Add(dlg.Result);
            if (_data.SelectedId == null) _data.SelectedId = dlg.Result.Id;
            Store.Save(_data);
        }
        RebuildSoon();
        UpdateUi();
    }

    private void EditProxy(ProxyItem old)
    {
        ProxyItem updated;
        using (var dlg = new ProxyDialog(old))
        {
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            updated = dlg.Result;
        }
        int i = _data.Proxies.FindIndex(x => x.Id == old.Id);
        if (i < 0) return;
        _data.Proxies[i] = updated;
        Store.Save(_data);
        bool wasActive = _tun.Running && _activeId == old.Id;
        RebuildSoon();
        UpdateUi();
        if (wasActive) Connect(updated);
    }

    private async void DeleteProxy(ProxyItem p)
    {
        if (MessageBox.Show("Удалить «" + p.Name + "»?", "My Proxy",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        if (_tun.Running && _activeId == p.Id) await DisconnectAsync();
        _data.Proxies.RemoveAll(x => x.Id == p.Id);
        if (_data.SelectedId == p.Id) _data.SelectedId = _data.Proxies.FirstOrDefault() != null ? _data.Proxies[0].Id : null;
        Store.Save(_data);
        RebuildSoon();
        UpdateUi();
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
        Application.RemoveMessageFilter(_wheel);
        _logTimer.Stop();
        _tun.Stop();
        _tray.Visible = false;
        _tray.Dispose();
        base.OnFormClosed(e);
    }
}
