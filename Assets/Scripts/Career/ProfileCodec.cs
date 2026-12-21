using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

/// <summary>Turns a <see cref="PlayerProfile"/> into save text and back. One <c>key=value</c> per line,
/// <c>v=</c> first and a <c>sum=</c> checksum last, so a truncated or hand-edited save is refused
/// rather than loaded half-right. Keys a later version adds are optional with defaults.</summary>
public static class ProfileCodec
{
    public const int Version = 1;
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static string Encode(PlayerProfile p)
    {
        var sb = new StringBuilder();
        void Line(string key, string value) => sb.Append(key).Append('=').Append(value).Append('\n');
        Line("v", Version.ToString(Inv));
        Line("cash", p.Cash.ToString(Inv));
        Line("car", p.CurrentCarId);
        Line("owned", string.Join(",", p.OwnedCars));
        foreach (var kv in p.Levels) Line("lv." + kv.Key, string.Join(",", kv.Value));
        Line("ladder", p.LadderIndex.ToString(Inv));
        Line("ads", p.RemoveAds ? "1" : "0");
        Line("starter", p.StarterPackBought ? "1" : "0");
        Line("sessions", p.Sessions.ToString(Inv));
        Line("since", p.RacesSinceInterstitial.ToString(Inv));
        Line("nitro", p.NitroBonusNextRace ? "1" : "0");
        foreach (string tx in p.FulfilledTransactions) Line("tx", tx);
        string body = sb.ToString();
        return body + "sum=" + Checksum(body) + "\n";
    }

    public static bool TryDecode(string text, out PlayerProfile profile)
    {
        profile = null;
        if (string.IsNullOrEmpty(text)) return false;
        int sumAt = text.LastIndexOf("sum=", StringComparison.Ordinal);
        if (sumAt < 0 || (sumAt > 0 && text[sumAt - 1] != '\n')) return false;
        string body = text.Substring(0, sumAt);
        if (text.Substring(sumAt + 4).Trim() != Checksum(body)) return false;

        var p = new PlayerProfile();
        var seen = new HashSet<string>();
        foreach (string line in body.Split('\n'))
        {
            if (line.Length == 0) continue;
            int eq = line.IndexOf('=');
            if (eq <= 0) return false;
            string key = line.Substring(0, eq), value = line.Substring(eq + 1);
            seen.Add(key);
            switch (key)
            {
                case "v":        if (!Int(value, out int v) || v < 1 || v > Version) return false; break; // older layouts are read; missing keys keep defaults
                case "cash":     if (!Int(value, out p.Cash)) return false; break;
                case "car":      p.CurrentCarId = value; break;
                case "owned":    p.OwnedCars.AddRange(value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)); break;
                case "ladder":   if (!Int(value, out p.LadderIndex)) return false; break;
                case "ads":      p.RemoveAds = value == "1"; break;
                case "starter":  p.StarterPackBought = value == "1"; break;
                case "sessions": if (!Int(value, out p.Sessions)) return false; break;
                case "since":    if (!Int(value, out p.RacesSinceInterstitial)) return false; break;
                case "nitro":    p.NitroBonusNextRace = value == "1"; break;
                case "tx":       p.FulfilledTransactions.Add(value); break;
                default:
                    if (key.StartsWith("lv.", StringComparison.Ordinal))
                    {
                        string[] parts = value.Split(',');
                        if (parts.Length != 5) return false;
                        var levels = new int[5];
                        for (int i = 0; i < 5; i++)
                        {
                            if (!int.TryParse(parts[i], NumberStyles.Integer, Inv, out levels[i])) return false;
                            levels[i] = Math.Max(0, Math.Min(Tuning.MaxLevel, levels[i]));
                        }
                        p.Levels[key.Substring(3)] = levels;
                    }
                    break; // unknown keys from a later save layout are ignored
            }
        }
        foreach (string required in new[] { "v", "cash", "car", "owned", "ladder" })
            if (!seen.Contains(required)) return false;
        if (p.Cash < 0 || p.LadderIndex < 0 || p.Sessions < 0 || p.RacesSinceInterstitial < 0) return false;
        if (!p.OwnedCars.Contains(p.CurrentCarId)) return false;
        foreach (string car in p.OwnedCars) p.LevelsFor(car);
        profile = p;
        return true;
    }

    /// <summary>FNV-1a 32 of the text's UTF-8 bytes, as 8 hex digits. Catches damage, not cheating.</summary>
    public static string Checksum(string text)
    {
        uint h = 2166136261;
        foreach (byte b in Encoding.UTF8.GetBytes(text)) { h ^= b; h *= 16777619; }
        return h.ToString("x8", Inv);
    }

    private static bool Int(string s, out int value) => int.TryParse(s, NumberStyles.Integer, Inv, out value);
}
