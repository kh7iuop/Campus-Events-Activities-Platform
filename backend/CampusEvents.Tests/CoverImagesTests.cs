using CampusEvents.Web.Models;
using CampusEvents.Web.Services;

namespace CampusEvents.Tests;

public class CoverImagesTests
{
    [Fact]
    public void Title_keyword_wins_over_category()
    {
        var e = new Event { Id = 1, Title = "Campus Hackathon 2026", Category = new Category { Name = "Meetup" } };
        Assert.Equal("/images/events/hackathon.jpg", CoverImages.For(e));
    }

    [Fact]
    public void Category_is_used_when_title_has_no_keyword()
    {
        var e = new Event { Id = 0, Title = "Something new", Category = new Category { Name = "Sports" } };
        Assert.Equal("/images/events/football.jpg", CoverImages.For(e));
    }

    [Fact]
    public void Unknown_category_gets_a_stable_fallback_photo()
    {
        var e = new Event { Id = 7, Title = "Mystery", Category = new Category { Name = "Brand new" } };
        Assert.Equal(CoverImages.For(e), CoverImages.For(e));
        Assert.StartsWith("/images/events/", CoverImages.For(e));
    }

    [Fact]
    public void Every_photo_the_helper_can_return_exists_on_disk()
    {
        var dir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../frontend/public/images/events"));
        var names = new[] { "Workshop", "Competition", "Meetup", "Seminar", "Sports", "Culture", "Other" }
            .SelectMany(c => Enumerable.Range(0, 6).Select(i => CoverImages.ForCategory(c, i))).Distinct();
        foreach (var url in names) Assert.True(File.Exists(Path.Combine(dir, Path.GetFileName(url))), url);
    }
}
