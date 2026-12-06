using CampusEvents.Web.Models;
using CampusEvents.Web.Services;
using Moq;

namespace CampusEvents.Tests;

/// <summary>
/// Where a hand-written fake is not the clearest choice, the dependency is mocked with Moq:
/// the services only ever see IClock, so the test decides what "now" means.
/// </summary>
public class MockingTests : TestBase
{
    private static Mock<IClock> ClockAt(DateTime now)
    {
        var clock = new Mock<IClock>();
        clock.SetupGet(c => c.Now).Returns(now);
        return clock;
    }

    [Fact]
    public async Task Create_StampsCreatedAtFromTheInjectedClock()
    {
        var now = new DateTime(2026, 5, 4, 8, 30, 0);
        var svc = new EventService(Db, ClockAt(now).Object);
        var input = ValidInput();
        input.StartDate = now.AddDays(10);
        input.EndDate = now.AddDays(10).AddHours(2);

        var r = await svc.CreateAsync(AsOrg1, input);

        Assert.True(r.Success);
        Assert.Equal(now, r.Value!.CreatedAt);
    }

    [Fact]
    public async Task AvailabilityFilter_UsesTheInjectedClock_ToHideEndedEvents()
    {
        var ev = NewEvent(startDays: 3);
        var afterItEnded = ev.EndDate.AddHours(1);
        var svc = new EventService(Db, ClockAt(afterItEnded).Object);

        var page = await svc.SearchPublishedAsync(new EventQuery { AvailableOnly = true });

        Assert.DoesNotContain(page.Items, e => e.Id == ev.Id);
    }
}
