using CampusEvents.Web.Models;
using CampusEvents.Web.Services;
using Xunit;

namespace CampusEvents.Tests;

public class AdminServiceTests : TestBase
{
    private AdminService Svc => new(Db, Clock);

    [Fact]
    public async Task Dashboard_CountsAreCorrect()
    {
        var a = NewEvent(capacity: 5); NewEvent(EventStatus.Draft); NewEvent(EventStatus.Cancelled); NewEvent(startDays: -3);
        var regs = new RegistrationService(Db, Clock);
        await regs.RegisterAsync(AsStu1, a.Id); await regs.RegisterAsync(AsStu2, a.Id); await regs.RegisterAsync(AsStu3, a.Id);
        await regs.CancelAsync(AsStu3, a.Id);
        var s = (await Svc.GetDashboardAsync(AsAdmin)).Value!;
        Assert.Equal(6, s.TotalUsers); Assert.Equal(3, s.Students); Assert.Equal(2, s.Organizers); Assert.Equal(1, s.Admins);
        Assert.Equal(4, s.TotalEvents); Assert.Equal(1, s.DraftEvents); Assert.Equal(1, s.CancelledEvents); Assert.Equal(2, s.PublishedEvents);
        Assert.Equal(1, s.UpcomingEvents);
        Assert.Equal(2, s.ActiveRegistrations);
    }

    [Fact] public async Task Dashboard_NonAdmin_IsForbidden() => Assert.Equal(ErrorKind.Forbidden, (await Svc.GetDashboardAsync(AsOrg1)).Kind);
    [Fact] public async Task ListUsers_NonAdmin_IsForbidden() => Assert.Equal(ErrorKind.Forbidden, (await Svc.ListUsersAsync(AsStu1)).Kind);

    [Fact]
    public async Task Deactivate_User_Works_ButNotYourself()
    {
        Assert.True((await Svc.SetUserActiveAsync(AsAdmin, Stu1.Id, false)).Success);
        Assert.False(Db.Users.Find(Stu1.Id)!.IsActive);
        Assert.Equal(ErrorKind.Conflict, (await Svc.SetUserActiveAsync(AsAdmin, Admin.Id, false)).Kind);
    }

    [Fact] public async Task Deactivate_ByNonAdmin_IsForbidden() => Assert.Equal(ErrorKind.Forbidden, (await Svc.SetUserActiveAsync(AsOrg1, Stu1.Id, false)).Kind);
    [Fact] public async Task Deactivate_UnknownUser_IsNotFound() => Assert.Equal(ErrorKind.NotFound, (await Svc.SetUserActiveAsync(AsAdmin, 999, false)).Kind);

    [Fact]
    public async Task ChangeRole_Works_ForAdmin_RejectsUnknownRole_AndSelf()
    {
        Assert.True((await Svc.ChangeUserRoleAsync(AsAdmin, Stu1.Id, RoleNames.Organizer)).Success);
        Assert.Equal(Db.Roles.First(r => r.Name == RoleNames.Organizer).Id, Db.Users.Find(Stu1.Id)!.RoleId);
        Assert.Equal(ErrorKind.Validation, (await Svc.ChangeUserRoleAsync(AsAdmin, Stu1.Id, "Hacker")).Kind);
        Assert.Equal(ErrorKind.Conflict, (await Svc.ChangeUserRoleAsync(AsAdmin, Admin.Id, RoleNames.Student)).Kind);
        Assert.Equal(ErrorKind.Forbidden, (await Svc.ChangeUserRoleAsync(AsStu2, Stu1.Id, RoleNames.Admin)).Kind);
    }

    [Fact]
    public async Task AddCategory_Validates_AndRejectsDuplicates()
    {
        Assert.True((await Svc.AddCategoryAsync(AsAdmin, "Music")).Success);
        Assert.Equal(ErrorKind.Conflict, (await Svc.AddCategoryAsync(AsAdmin, "Music")).Kind);
        Assert.Equal(ErrorKind.Validation, (await Svc.AddCategoryAsync(AsAdmin, "x")).Kind);
        Assert.Equal(ErrorKind.Forbidden, (await Svc.AddCategoryAsync(AsOrg1, "Art")).Kind);
    }
}
