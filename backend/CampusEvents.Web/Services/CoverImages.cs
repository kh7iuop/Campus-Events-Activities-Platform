using CampusEvents.Web.Models;

namespace CampusEvents.Web.Services;

/// <summary>
/// Picks a real cover photo for an event. No database column needed: a keyword in the title wins,
/// otherwise the category decides, otherwise a stable fallback based on the event id.
/// Photos live in frontend/public/images/events (see CREDITS.md there).
/// </summary>
public static class CoverImages
{
    private const string Base = "/images/events/";

    private static readonly (string Keyword, string File)[] TitleKeywords =
    {
        ("asp.net", "workshop-coding.jpg"), ("hackathon", "hackathon.jpg"), ("photo", "photography.jpg"),
        ("career", "career-talk.jpg"), ("football", "football.jpg"), ("cultur", "cultural-night.jpg"),
        ("sql", "database.jpg"), ("chess", "chess.jpg"), ("speaking", "public-speaking.jpg"), ("robot", "robotics.jpg"),
    };

    private static readonly Dictionary<string, string[]> ByCategory = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Workshop"] = new[] { "workshop-coding.jpg", "database.jpg" },
        ["Competition"] = new[] { "hackathon.jpg", "robotics.jpg" },
        ["Meetup"] = new[] { "meetup.jpg", "friends.jpg" },
        ["Seminar"] = new[] { "career-talk.jpg", "conference.jpg" },
        ["Sports"] = new[] { "football.jpg" },
        ["Culture"] = new[] { "cultural-night.jpg", "concert.jpg" },
    };

    private static readonly string[] Fallback = { "graduation.jpg", "library.jpg", "conference.jpg", "friends.jpg", "meetup.jpg" };

    public static string For(Event e)
    {
        var title = e.Title ?? "";
        foreach (var (keyword, file) in TitleKeywords)
            if (title.Contains(keyword, StringComparison.OrdinalIgnoreCase)) return Base + file;
        return ForCategory(e.Category?.Name, e.Id);
    }

    public static string ForCategory(string? category, int seed = 0)
    {
        if (category != null && ByCategory.TryGetValue(category, out var files)) return Base + files[Math.Abs(seed) % files.Length];
        return Base + Fallback[Math.Abs(seed) % Fallback.Length];
    }
}
