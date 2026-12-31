using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Stoll;

internal static class Observations
{
    private static readonly TimeZoneInfo BerlinZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");
    private static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");
    internal static DateTimeOffset Berlin(DateTimeOffset time) => TimeZoneInfo.ConvertTime(time, BerlinZone);
    private static string Print(FormattableString value) => value.ToString(German);
    private static bool Recent(DateTimeOffset time, DateTimeOffset now, int hours) => time <= now && time >= now.AddHours(-hours);

    private sealed record Quake(DateTimeOffset Time, string Place, double Magnitude, double Depth)
    {
        public override string ToString() => Print($"{Berlin(Time):dd.MM. HH:mm} {Place}, M{Magnitude:0.0}, {Depth:0} km");
    }

    internal static string? Earthquakes(JsonElement root, DateTimeOffset now)
    {
        var generated = DateTimeOffset.FromUnixTimeMilliseconds(root.GetProperty("metadata").GetProperty("generated").GetInt64());
        if (!Recent(generated, now.AddMinutes(1), 1)) return null;

        var quakes = new List<Quake>();
        foreach (var feature in root.GetProperty("features").EnumerateArray())
        {
            var data = feature.GetProperty("properties");
            if (data.GetProperty("type").GetString() != "earthquake") continue;
            var time = DateTimeOffset.FromUnixTimeMilliseconds(data.GetProperty("time").GetInt64());
            if (!Recent(time, now, 24)) continue;
            var place = data.GetProperty("place").GetString() ?? "";
            place = Regex.Replace(place, @"[^\p{L}\p{M}0-9 ,.'-]", "").Trim();
            if (place.Length > 40) place = "…" + place[^39..];
            if (place.Length == 0) place = "Ort unbekannt";
            var magnitude = data.GetProperty("mag").GetDouble();
            var depth = feature.GetProperty("geometry").GetProperty("coordinates")[2].GetDouble();
            if (magnitude is >= 4.5 and <= 10 && depth is >= -10 and <= 800)
                quakes.Add(new Quake(time, place, magnitude, depth));
        }
        string summary = $"USGS: {quakes.Count} Beben ab M4,5 in 24 h";
        if (quakes.Count == 0) return summary;
        var deepest = quakes.MaxBy(q => q.Depth)!;
        var strongest = quakes.MaxBy(q => q.Magnitude)!;
        return $"{summary}. Tiefstes: {deepest} (tief ab 300 km, bis ca. 700 km)." +
               (strongest == deepest ? "" : $" Stärkstes: {strongest}.");
    }

    internal static string? MagneticField(JsonElement root, DateTimeOffset now)
    {
        var values = root.GetProperty("Kp");
        var periods = root.GetProperty("datetime").EnumerateArray()
            .Select((time, i) => (Start: time.GetDateTimeOffset(), Value: values[i]))
            .Where(p => Recent(p.Start, now, 24) && p.Start.AddHours(3) <= now && p.Value.ValueKind == JsonValueKind.Number)
            .Select(p => (p.Start, Kp: p.Value.GetDouble()))
            .Where(p => p.Kp is >= 0 and <= 9).OrderByDescending(p => p.Start).ToArray();
        if (periods.Length == 0 || !Recent(periods[0].Start, now, 7)) return null;
        var (start, kp) = periods[0];
        var peak = periods.MaxBy(p => p.Kp);
        return Print($"GFZ Potsdam: Erdmagnetfeld {Berlin(start):dd.MM. HH}–{Berlin(start.AddHours(3)):HH} Uhr Kp {kp:0.##} (0–9, ruhig bis 2, Sturm ab 5).") +
               (peak.Kp >= 5 && peak.Kp > kp ? Print($" Zuvor {Berlin(peak.Start):dd.MM. HH} Uhr Kp {peak.Kp:0.##}.") : "");
    }

    internal static string? Wind(JsonElement root, DateTimeOffset now)
    {
        if (root.GetArrayLength() == 0) return null;
        var wind = root[0];
        var time = wind.GetProperty("time_tag").GetDateTimeOffset();
        var speed = wind.GetProperty("proton_speed").GetDouble();
        return Recent(time, now, 1) && speed is > 0 and < 10000
            ? Print($"NOAA {Berlin(time):dd.MM. HH:mm}: Sonnenwind {speed:0} km/s (typisch 400, schnell 500–800).") : null;
    }

    internal static string? Flare(JsonElement root, DateTimeOffset now)
    {
        if (root.GetArrayLength() == 0) return null;
        var flare = root[0];
        var peak = flare.GetProperty("max_time").GetDateTimeOffset();
        var strength = flare.GetProperty("max_class").GetString();
        return Recent(peak, now, 24) && strength != null && Regex.IsMatch(strength, @"\A[ABCMX][0-9]{1,3}(?:\.[0-9]{1,2})?\z")
            ? Print($"NOAA: Sonnenausbruch, Maximum {Berlin(peak):dd.MM. HH:mm} {strength} (A/B schwach, C klein, M mittel, X stark).") : null;
    }

    internal static string? Moon(JsonElement root, DateTimeOffset now)
    {
        var data = root.GetProperty("properties").GetProperty("data");
        var date = new DateTimeOffset(data.GetProperty("year").GetInt32(), data.GetProperty("month").GetInt32(),
            data.GetProperty("day").GetInt32(), 12, 0, 0, TimeSpan.Zero);
        var phase = data.GetProperty("curphase").GetString() switch
        {
            "New Moon" => "Neumond",
            "Full Moon" => "Vollmond",
            "Waxing Crescent" or "Waxing Gibbous" or "First Quarter" => "zunehmend",
            "Waning Crescent" or "Waning Gibbous" or "Last Quarter" => "abnehmend",
            _ => null
        };
        var fraction = data.GetProperty("fracillum").GetString()?.TrimEnd('%');
        return date.Date == now.UtcDateTime.Date && phase != null && int.TryParse(fraction, out int percent) && percent is >= 0 and <= 100
            ? Print($"Mond {Berlin(date):dd.MM. HH} Uhr: {phase}, {percent} % beleuchtet.") : null;
    }

    internal static string? Asteroid(JsonElement root, DateTimeOffset now)
    {
        if (!root.TryGetProperty("data", out var data) || data.GetArrayLength() == 0) return null;
        var fields = root.GetProperty("fields").EnumerateArray().Select(f => f.GetString()).ToArray();
        string Field(string name) => data[0][Array.IndexOf(fields, name)].GetString()!;
        var name = Field("des");
        var distance = double.Parse(Field("dist"), CultureInfo.InvariantCulture);
        var speed = double.Parse(Field("v_rel"), CultureInfo.InvariantCulture);
        // JPL gives ephemeris time (TDB). Report only the approximate date.
        var date = DateTimeOffset.ParseExact(Field("cd"), "yyyy-MMM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
        if (date <= now || date > now.AddDays(7) || !Regex.IsMatch(name, @"\A[A-Za-z0-9 -]{1,24}\z") ||
            distance is not (> 0 and <= 0.05) || speed is not (> 0 and < 150)) return null;
        const double lunarDistanceInAu = 384400.0 / 149597870.7;
        return Print($"JPL: Asteroid {name}, Vorbeiflug ca. {Berlin(date):dd.MM.}, {distance / lunarDistanceInAu:0.##} Mondentfernungen, {speed:0.#} km/s (Prognose).");
    }
}
