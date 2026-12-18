using System.Diagnostics;

namespace MyProxy;

public static class Lang
{
    public static string Code = "ru";

    public static string T(string ru, string en)
    {
        return Code == "en" ? en : ru;
    }

    public static string PresetName(string ru)
    {
        if (Code != "en") return ru;
        switch (ru)
        {
            case "Мята и пурпур": return "Mint & purple";
            case "Лагуна": return "Lagoon";
            case "Сирень": return "Lilac";
            case "Закат": return "Sunset";
            case "Лайм": return "Lime";
            default: return ru;
        }
    }
}

public static class Donate
{
    public const string Tag = "@ZORITR";

    public static string Url
    {
        get { return "https://t.me/" + Tag.TrimStart('@'); }
    }

    public static string Short
    {
        get { return "t.me/" + Tag.TrimStart('@'); }
    }

    public static void Open()
    {
        try { Process.Start(new ProcessStartInfo(Url) { UseShellExecute = true }); }
        catch { }
    }
}
