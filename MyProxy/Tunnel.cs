using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;

namespace MyProxy;

/// <summary>Запускает sing-box с TUN-адаптером и выбранным прокси.</summary>
public class Tunnel
{
    public static string LogFile => Path.Combine(Store.Dir, "singbox.log");
    private static string Exe => Path.Combine(AppContext.BaseDirectory, "sing-box.exe");
    private static string CfgFile => Path.Combine(Store.Dir, "config.json");

    private Process _proc;
    private readonly object _lock = new object();
    private readonly List<string> _lines = new List<string>();

    public event Action Died;

    public bool Running
    {
        get
        {
            var p = _proc;
            try { return p != null && !p.HasExited; } catch { return false; }
        }
    }

    /// <summary>Убивает забытые sing-box.exe от прошлого запуска (если программа упала).</summary>
    public static void KillStale()
    {
        foreach (var p in Process.GetProcessesByName("sing-box"))
        {
            try
            {
                var path = p.MainModule?.FileName;
                if (string.Equals(path, Exe, StringComparison.OrdinalIgnoreCase))
                {
                    p.Kill(true);
                    p.WaitForExit(3000);
                }
            }
            catch { }
        }
    }

    // убирает цветовые коды терминала (ESC [ ... буква)
    private static string StripAnsi(string s)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] == (char)27)
            {
                i++;
                if (i < s.Length && s[i] == '[')
                {
                    i++;
                    while (i < s.Length && !char.IsLetter(s[i])) i++;
                }
                else
                {
                    i--;
                }
                continue;
            }
            sb.Append(s[i]);
        }
        return sb.ToString();
    }

    private void OnLine(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return;
        s = StripAnsi(s);
        lock (_lock)
        {
            _lines.Add(s);
            if (_lines.Count > 30) _lines.RemoveAt(0);
            try { File.AppendAllText(LogFile, s + Environment.NewLine); } catch { }
        }
    }

    private string Tail()
    {
        lock (_lock)
        {
            int from = Math.Max(0, _lines.Count - 8);
            var sb = new StringBuilder();
            for (int i = from; i < _lines.Count; i++) sb.AppendLine(_lines[i]);
            var s = sb.ToString().Trim();
            return s.Length == 0 ? "(sing-box ничего не написал)" : s;
        }
    }

    /// <summary>null = успех, иначе текст ошибки.</summary>
    public string Start(ProxyItem p)
    {
        Stop();

        if (!File.Exists(Exe))
            return "Не найден sing-box.exe рядом с MyProxy.exe.\nРаспакуй весь архив целиком в одну папку.";
        if (!File.Exists(Path.Combine(AppContext.BaseDirectory, "wintun.dll")))
            return "Не найден wintun.dll рядом с MyProxy.exe.\nРаспакуй весь архив целиком в одну папку.";

        Directory.CreateDirectory(Store.Dir);
        lock (_lock)
        {
            _lines.Clear();
            try { File.Delete(LogFile); } catch { }
        }
        File.WriteAllText(CfgFile, BuildConfig(p));

        var psi = new ProcessStartInfo
        {
            FileName = Exe,
            Arguments = "run -c \"" + CfgFile + "\"",
            WorkingDirectory = AppContext.BaseDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        var proc = new Process { StartInfo = psi, EnableRaisingEvents = true };
        proc.OutputDataReceived += (s, e) => OnLine(e.Data);
        proc.ErrorDataReceived += (s, e) => OnLine(e.Data);
        proc.Exited += (s, e) =>
        {
            if (ReferenceEquals(_proc, proc)) Died?.Invoke();
        };

        _proc = proc;
        proc.Start();
        proc.BeginOutputReadLine();
        proc.BeginErrorReadLine();

        // ждём 3 секунды: если конфиг/адаптер не взлетели, sing-box упадёт сразу
        for (int i = 0; i < 30; i++)
        {
            Thread.Sleep(100);
            if (proc.HasExited)
            {
                var msg = Tail();
                Stop();
                return "sing-box завершился:\n" + msg;
            }
        }
        return null;
    }

    public void Stop()
    {
        var p = _proc;
        _proc = null;
        if (p == null) return;
        try
        {
            if (!p.HasExited)
            {
                p.Kill(true);
                p.WaitForExit(3000);
            }
        }
        catch { }
        try { p.Dispose(); } catch { }
    }

    private static string BuildConfig(ProxyItem p)
    {
        var proxy = new Dictionary<string, object>
        {
            ["type"] = p.Type == ProxyType.Socks5 ? "socks" : "http",
            ["tag"] = "proxy",
            ["server"] = p.Host,
            ["server_port"] = p.Port
        };
        if (p.Type == ProxyType.Socks5) proxy["version"] = "5";
        if (!string.IsNullOrEmpty(p.User))
        {
            proxy["username"] = p.User;
            proxy["password"] = p.Pass ?? "";
        }
        if (p.Type == ProxyType.Https)
        {
            proxy["tls"] = new Dictionary<string, object>
            {
                ["enabled"] = true,
                ["server_name"] = p.Host
            };
        }

        var cfg = new Dictionary<string, object>
        {
            ["log"] = new { level = "warn", timestamp = true },
            ["dns"] = new
            {
                servers = new object[]
                {
                    new { tag = "remote", address = "https://1.1.1.1/dns-query", detour = "proxy" },
                    new { tag = "local", address = "local" }
                },
                rules = new object[]
                {
                    new { outbound = "any", server = "local" }
                },
                final = "remote",
                strategy = "ipv4_only"
            },
            ["inbounds"] = new object[]
            {
                new
                {
                    type = "tun",
                    tag = "tun-in",
                    inet4_address = "172.19.0.1/30",
                    auto_route = true,
                    strict_route = true,
                    stack = "mixed",
                    sniff = true
                }
            },
            ["outbounds"] = new object[]
            {
                proxy,
                new { type = "direct", tag = "direct" },
                new { type = "dns", tag = "dns-out" }
            },
            ["route"] = new
            {
                auto_detect_interface = true,
                final = "proxy",
                rules = new object[]
                {
                    new { protocol = "dns", outbound = "dns-out" },
                    new { ip_is_private = true, outbound = "direct" }
                }
            }
        };

        return JsonSerializer.Serialize(cfg, new JsonSerializerOptions { WriteIndented = true });
    }
}
