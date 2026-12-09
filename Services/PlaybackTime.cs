namespace SeriesWatcher.Services;

public static class PlaybackTime
{
    public static string Format(int totalSeconds)
    {
        if (totalSeconds < 0)
        {
            totalSeconds = 0;
        }

        var hours = totalSeconds / 3600;
        var minutes = totalSeconds % 3600 / 60;
        var seconds = totalSeconds % 60;

        return hours > 0
            ? $"{hours}:{minutes:00}:{seconds:00}"
            : $"{minutes}:{seconds:00}";
    }

    public static bool TryParse(string? text, out int totalSeconds)
    {
        totalSeconds = 0;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var parts = text.Trim().Split(':');
        if (parts.Length is < 1 or > 3)
        {
            return false;
        }

        if (!parts.All(p => int.TryParse(p, out _)))
        {
            return false;
        }

        var values = parts.Select(int.Parse).ToArray();
        if (values.Any(v => v < 0))
        {
            return false;
        }

        totalSeconds = values.Length switch
        {
            1 => values[0],
            2 => values[0] * 60 + values[1],
            _ => values[0] * 3600 + values[1] * 60 + values[2]
        };

        return true;
    }
}
