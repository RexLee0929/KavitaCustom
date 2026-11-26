using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Kavita.Services.Scanner;

/// <summary>
/// Represents a series.json sidecar file placed in the series folder on disk.
/// Only read for <see cref="Kavita.Models.Entities.Enums.LibraryType.MangaCustom"/> libraries.
///
/// Supported schema (all fields optional, JSON keys case-insensitive, comments and trailing commas allowed):
/// <code>
/// {
///   "sortName": "エヴァンゲリオン碇真嗣育成計画",
///   "localizedName": "EVA碇真嗣育成计划",
///   "summary": "...",
///   "status": "Completed",              // Ongoing | Hiatus | Completed | Cancelled | Ended
///   "releaseYear": 2005,
///   "language": "zh",
///   "ageRating": "Teen",                // same strings ComicInfo.xml accepts
///   "publisher": "Kadokawa",
///   "webLinks": ["https://bgm.tv/subject/426", "https://anilist.co/manga/33500"],
///   "totalBookCount": 6,
///   "genres": ["Comedy", "Drama"],
///   "tags": ["4koma"],
///   "seriesGroup": "新世纪福音战士",         // 合集/书单，等价 ComicInfo.xml 的 SeriesGroup；逗号分隔多值或数组皆可
///   "people": {                          // or "authors"
///     "writer": ["..."],
///     "artist": ["..."],                 // alias of penciller
///     "coverArtist": ["..."],
///     "translator": ["..."],
///     "editor": ["..."],
///     "character": ["..."]
///   }
/// }
/// </code>
///
/// Priority when applying: series.json > ComicInfo.xml &gt; filename parsing.
/// Collections (合集): a series.json that carries "seriesGroup" is authoritative for the whole
/// series — the SeriesGroup of the files inside the series (cbz ComicInfo.xml) is not merged in.
/// Only when series.json has no "seriesGroup" does the scanner fall back to the files.
/// Every field respects the corresponding locked flag so user-locked metadata is never overridden.
/// Note: "name" is deliberately NOT applied — renaming after grouping would duplicate the series on next scan.
/// </summary>
public sealed class SeriesJsonSidecar
{
    public const string Filename = "series.json";

    public string? SortName { get; set; }
    public string? LocalizedName { get; set; }
    public string? Summary { get; set; }
    public string? Status { get; set; }
    public int? ReleaseYear { get; set; }
    public string? Language { get; set; }
    public string? AgeRating { get; set; }
    public string? Publisher { get; set; }
    public List<string>? WebLinks { get; set; }
    public int? TotalBookCount { get; set; }
    public List<string>? Genres { get; set; }
    public List<string>? Tags { get; set; }
    /// <summary>
    /// 合集/书单，等价 ComicInfo.xml 的 SeriesGroup —— 用同一个键名，方便与包内 XML 对照。
    /// 允许写成逗号分隔的字符串（"A,B"）或字符串数组（["A","B"]）。
    /// 扫描时优先于系列内文件（cbz）里的 SeriesGroup：侧车给了值就不再读文件的。
    /// </summary>
    [JsonConverter(typeof(CommaSeparatedStringListConverter))]
    public List<string>? SeriesGroup { get; set; }
    /// <summary>Role key (case-insensitive, see <see cref="NormalizeRoleKey"/>) -> person names</summary>
    public Dictionary<string, List<string>>? People { get; set; }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    /// <summary>
    /// Reads series.json from the given directory. Returns null when the file is absent or unparseable.
    /// </summary>
    public static SeriesJsonSidecar? TryRead(string? folderPath)
    {
        if (string.IsNullOrEmpty(folderPath) || !Directory.Exists(folderPath)) return null;

        var path = Path.Join(folderPath, Filename);
        if (!File.Exists(path)) return null;

        try
        {
            var json = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(json)) return null;

            var sidecar = JsonSerializer.Deserialize<SeriesJsonSidecar>(json, JsonOptions);
            if (sidecar == null) return null;

            // Support "authors" (flat list of names) as writers if "people" doesn't define them
            if (sidecar.Authors is {Count: > 0})
            {
                sidecar.People ??= new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
                if (!sidecar.People.ContainsKey("writer"))
                {
                    sidecar.People["writer"] = sidecar.Authors;
                }
            }

            sidecar.Normalize();
            return sidecar.HasAnyData ? sidecar : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>authors can also be a plain list of names (treated as writers)</summary>
    public List<string>? Authors { get; set; }

    private void Normalize()
    {
        if (People != null)
        {
            var normalized = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var (key, names) in People)
            {
                var roleKey = NormalizeRoleKey(key);
                if (roleKey == null || names == null || names.Count == 0) continue;
                var clean = names.Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => n.Trim()).Distinct().ToList();
                if (clean.Count == 0) continue;
                normalized[roleKey] = clean;
            }
            People = normalized.Count > 0 ? normalized : null;
        }

        WebLinks = CleanList(WebLinks);
        Genres = CleanList(Genres);
        Tags = CleanList(Tags);
        SeriesGroup = CleanList(SeriesGroup);
    }

    private static List<string>? CleanList(List<string>? list) =>
        list is not null && list.Any(s => !string.IsNullOrWhiteSpace(s))
            ? list.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).Distinct().ToList()
            : null;

    /// <summary>
    /// Maps a role key from the JSON to a canonical key usable with <see cref="Kavita.Models.Entities.Enums.PersonRole"/>.
    /// Accepts official role names and common aliases ("artist" -> "penciller").
    /// </summary>
    public static string? NormalizeRoleKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;
        return key.Trim().ToLowerInvariant() switch
        {
            "writer" => "writer",
            "author" => "writer",
            "artist" or "penciller" or "mangaka" => "penciller",
            "inker" => "inker",
            "colorist" => "colorist",
            "letterer" => "letterer",
            "coverartist" or "cover artist" => "coverartist",
            "editor" => "editor",
            "publisher" => "publisher",
            "translator" => "translator",
            "character" or "characters" => "character",
            "imprint" => "imprint",
            "team" or "teams" => "team",
            "location" or "locations" => "location",
            _ => null
        };
    }

    public bool HasAnyData =>
        !string.IsNullOrWhiteSpace(SortName) ||
        !string.IsNullOrWhiteSpace(LocalizedName) ||
        !string.IsNullOrWhiteSpace(Summary) ||
        !string.IsNullOrWhiteSpace(Status) ||
        ReleaseYear.HasValue ||
        !string.IsNullOrWhiteSpace(Language) ||
        !string.IsNullOrWhiteSpace(AgeRating) ||
        !string.IsNullOrWhiteSpace(Publisher) ||
        WebLinks is {Count: > 0} ||
        TotalBookCount.HasValue ||
        Genres is {Count: > 0} ||
        Tags is {Count: > 0} ||
        SeriesGroup is {Count: > 0} ||
        People is {Count: > 0};
}

/// <summary>
/// Reads a value that may be written either as a comma separated string ("A,B") or as an array of
/// strings (["A","B"]). Both forms are split on commas into a clean, de-duplicated list.
/// Kept lenient on purpose: a single badly shaped field must not make the whole series.json unreadable.
/// </summary>
internal sealed class CommaSeparatedStringListConverter : JsonConverter<List<string>?>
{
    private static readonly char[] Separators = [',', '，'];

    public override List<string>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var values = new List<string>();

        switch (reader.TokenType)
        {
            case JsonTokenType.Null:
                return null;
            case JsonTokenType.String:
                Add(values, reader.GetString());
                break;
            case JsonTokenType.StartArray:
                while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                {
                    if (reader.TokenType == JsonTokenType.String)
                    {
                        Add(values, reader.GetString());
                    }
                    else
                    {
                        reader.Skip();
                    }
                }
                break;
            default:
                reader.Skip();
                return null;
        }

        return values.Count > 0 ? values : null;
    }

    private static void Add(List<string> values, string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return;

        foreach (var part in raw.Split(Separators, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (!values.Contains(part, StringComparer.Ordinal))
            {
                values.Add(part);
            }
        }
    }

    public override void Write(Utf8JsonWriter writer, List<string>? value, JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        foreach (var item in value ?? [])
        {
            writer.WriteStringValue(item);
        }
        writer.WriteEndArray();
    }
}
