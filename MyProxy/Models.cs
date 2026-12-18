using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MyProxy;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ProxyType { Socks5, Http, Https }

public class ProxyItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = "";
    public ProxyType Type { get; set; } = ProxyType.Socks5;
    public string Host { get; set; } = "";
    public int Port { get; set; }
    public string User { get; set; } = "";
    public string Pass { get; set; } = "";

    public override string ToString() => $"{Name}   [{Type} {Host}:{Port}]";
}

public class AppData
{
    public List<ProxyItem> Proxies { get; set; } = new List<ProxyItem>();
    public string SelectedId { get; set; }

    // 0..4 = готовые пресеты, -1 = свои цвета
    public int ThemeIndex { get; set; } = 0;
    public int CustomA { get; set; } = 0;
    public int CustomB { get; set; } = 0;

    public string Language { get; set; }
}

public static class Store
{
    public static readonly string Dir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MyProxy");

    private static string DataPath => Path.Combine(Dir, "data.json");

    private static readonly JsonSerializerOptions Opts = new JsonSerializerOptions { WriteIndented = true };

    public static AppData Load()
    {
        try
        {
            if (File.Exists(DataPath))
                return JsonSerializer.Deserialize<AppData>(File.ReadAllText(DataPath)) ?? new AppData();
        }
        catch { }
        return new AppData();
    }

    public static void Save(AppData d)
    {
        Directory.CreateDirectory(Dir);
        File.WriteAllText(DataPath, JsonSerializer.Serialize(d, Opts));
    }
}
