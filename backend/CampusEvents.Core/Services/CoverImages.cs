using CampusEvents.Core.Models;

namespace CampusEvents.Core.Services;

/// <summary>
/// Picks the cover photo of an event, so the database does not need a photo column:
/// a keyword in the title wins, otherwise the category decides, otherwise a fixed
/// fallback. The files are in front/images/events (see CREDITS.md there).
/// </summary>
public static class CoverImages
{
    private const string Folder = "/images/events/";

    private static readonly (string Keyword, string File)[] TitleKeywords =
    {
        ("asp.net", "workshop-coding.jpg"),
        ("hackathon", "hackathon.jpg"),
        ("photo", "photography.jpg"),
        ("career", "career-talk.jpg"),
        ("football", "football.jpg"),
        ("cultur", "cultural-night.jpg"),
        ("sql", "database.jpg"),
        ("chess", "chess.jpg"),
        ("speaking", "public-speaking.jpg"),
        ("robot", "robotics.jpg")
    };

    private static readonly Dictionary<string, string[]> ByCategory = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Workshop"] = new[] { "workshop-coding.jpg", "database.jpg" },
        ["Competition"] = new[] { "hackathon.jpg", "robotics.jpg" },
        ["Meetup"] = new[] { "meetup.jpg", "friends.jpg" },
        ["Seminar"] = new[] { "career-talk.jpg", "conference.jpg" },
        ["Sports"] = new[] { "football.jpg" },
        ["Culture"] = new[] { "cultural-night.jpg", "concert.jpg" }
    };

    private static readonly string[] Fallback = { "graduation.jpg", "library.jpg", "conference.jpg", "friends.jpg", "meetup.jpg" };

    public static string For(Event ev)
    {
        var title = ev.Title ?? "";
        foreach (var (keyword, file) in TitleKeywords)
            if (title.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                return Folder + file;

        return ForCategory(ev.Category?.Name, ev.Id);
    }

    public static string ForCategory(string? category, int seed = 0)
    {
        if (category != null && ByCategory.TryGetValue(category, out var files))
            return Folder + files[Math.Abs(seed) % files.Length];

        return Folder + Fallback[Math.Abs(seed) % Fallback.Length];
    }
}
