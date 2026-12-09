using System.IO;
using System.Text.RegularExpressions;

namespace SeriesWatcher.Services;

public static partial class TitleCleaner
{
    public static string FromFolderName(string folderPathOrName)
    {
        var name = Path.GetFileName(folderPathOrName.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        if (string.IsNullOrWhiteSpace(name))
        {
            return folderPathOrName;
        }

        var cleaned = name;
        cleaned = SeasonPackRegex().Replace(cleaned, " ");
        cleaned = YearRegex().Replace(cleaned, " ");
        cleaned = QualityRegex().Replace(cleaned, " ");
        cleaned = LanguageRegex().Replace(cleaned, " ");
        cleaned = ReleaseGroupRegex().Replace(cleaned, " ");
        cleaned = BracketRegex().Replace(cleaned, " ");
        cleaned = SeparatorRegex().Replace(cleaned, " ");
        cleaned = SpaceRegex().Replace(cleaned, " ").Trim(' ', '-', '_', '.');

        return string.IsNullOrWhiteSpace(cleaned) ? name : cleaned;
    }

    public static string ShortFileLabel(string filePath)
    {
        var fileName = Path.GetFileNameWithoutExtension(filePath);
        var (season, episode) = EpisodeParser.Parse(Path.GetFileName(filePath));
        if (season is not null && episode is not null)
        {
            return $"S{season:00}E{episode:00}";
        }

        var cleaned = TitleCleaner.FromFolderName(fileName);
        return cleaned.Length > 40 ? cleaned[..40] + "…" : cleaned;
    }

    [GeneratedRegex(@"[Ss]\d{1,2}\s*[.\-_ ]?\s*[Cc][Oo][Mm][Pp][Ll][Ee][Tt][Ee]|[Ss]eason\s*\d+|COMPLETE|COMPLETED", RegexOptions.IgnoreCase)]
    private static partial Regex SeasonPackRegex();

    [GeneratedRegex(@"(?:19|20)\d{2}")]
    private static partial Regex YearRegex();

    [GeneratedRegex(@"\b(?:\d{3,4}p|2160p|4K|UHD|HDR|DV|WEB[\- ]?DL|WEBRip|BluRay|Blu\-Ray|HDTV|x264|x265|h264|h265|HEVC|AVC|AAC|DTS|TrueHD|Atmos|REMUX|Proper|REPACK|EXTENDED|UNCUT|DSNP|AMZN|NF|HULU)\b", RegexOptions.IgnoreCase)]
    private static partial Regex QualityRegex();

    [GeneratedRegex(@"\b(?:Hun|Eng|Ger|Fra|Ita|Spa|Rus|Jpn|Kor|Chi|Multi|Dual|Subs?|Subbed|Dubbed)\b", RegexOptions.IgnoreCase)]
    private static partial Regex LanguageRegex();

    [GeneratedRegex(@"[-_.][A-Za-z0-9]+$", RegexOptions.IgnoreCase)]
    private static partial Regex ReleaseGroupRegex();

    [GeneratedRegex(@"[\[\(\{].*?[\]\)\}]")]
    private static partial Regex BracketRegex();

    [GeneratedRegex(@"[._]+")]
    private static partial Regex SeparatorRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex SpaceRegex();
}
