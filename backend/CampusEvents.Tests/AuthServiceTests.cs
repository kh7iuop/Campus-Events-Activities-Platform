using CampusEvents.Web.Models;
using CampusEvents.Web.Services;
using Xunit;

namespace CampusEvents.Tests;

public class AuthServiceTests : TestBase
{
    private AuthService Svc => new(Db, Clock);

    [Fact]
    public async Task Register_CreatesStudent_WithHashedPassword()
    {
        var r = await Svc.RegisterAsync("New Student", "New@Campus.test", "Passw0rdX");
        Assert.True(r.Success);
        var u = Db.Users.First(x => x.Email == "new@campus.test");   // email normalised
        Assert.NotEqual("Passw0rdX", u.PasswordHash);
        Assert.DoesNotContain("Passw0rdX", u.PasswordHash);
        Assert.Equal(RoleNames.Student, Db.Roles.Find(u.RoleId)!.Name);
    }

    [Fact]
    public async Task Register_SamePasswordTwice_ProducesDifferentHashes()
    {
        await Svc.RegisterAsync("User One", "one@c.test", "Passw0rdX"); await Svc.RegisterAsync("User Two", "two@c.test", "Passw0rdX");
        Assert.NotEqual(Db.Users.First(u => u.Email == "one@c.test").PasswordHash, Db.Users.First(u => u.Email == "two@c.test").PasswordHash);
    }

    [Fact]
    public async Task Register_CanChooseOrganizer_ButNeverAdmin()
    {
        var o = await Svc.RegisterAsync("Org Person", "o@c.test", "Passw0rdX", RoleNames.Organizer);
        var a = await Svc.RegisterAsync("Sneaky Admin", "a@c.test", "Passw0rdX", RoleNames.Admin);
        Assert.Equal(RoleNames.Organizer, Db.Roles.Find(o.Value!.RoleId)!.Name);
        Assert.Equal(RoleNames.Student, Db.Roles.Find(a.Value!.RoleId)!.Name);
    }

    [Fact]
    public async Task Register_DuplicateEmail_IsConflict_CaseInsensitive()
    {
        await Svc.RegisterAsync("User One", "dup@c.test", "Passw0rdX");
        Assert.Equal(ErrorKind.Conflict, (await Svc.RegisterAsync("User Two", "DUP@c.test", "Passw0rdX")).Kind);
    }

    [Theory]
    [InlineData("ab", "a@c.test", "Passw0rdX", "FullName")]
    [InlineData("Valid Name", "not-an-email", "Passw0rdX", "Email")]
    [InlineData("Valid Name", "a@c.test", "short1", "Password")]
    [InlineData("Valid Name", "a@c.test", "onlyletters", "Password")]
    [InlineData("Valid Name", "a@c.test", "12345678", "Password")]
    public async Task Register_InvalidInput_ReturnsFieldError(string n, string e, string p, string field)
    {
        var r = await Svc.RegisterAsync(n, e, p);
        Assert.Equal(ErrorKind.Validation, r.Kind);
        Assert.True(r.FieldErrors.ContainsKey(field));
    }

    [Fact]
    public async Task Login_CorrectCredentials_Succeeds()
    {
        await Svc.RegisterAsync("User One", "one@c.test", "Passw0rdX");
        var r = await Svc.LoginAsync(" ONE@c.test ", "Passw0rdX");
        Assert.True(r.Success);
        Assert.Equal("User One", r.Value!.FullName);
    }

    [Fact]
    public async Task Login_WrongPassword_AndUnknownEmail_GiveSameGenericMessage()
    {
        await Svc.RegisterAsync("User One", "one@c.test", "Passw0rdX");
        var wrong = await Svc.LoginAsync("one@c.test", "WrongPass1");
        var unknown = await Svc.LoginAsync("nobody@c.test", "Passw0rdX");
        Assert.False(wrong.Success); Assert.False(unknown.Success);
        Assert.Equal(wrong.Message, unknown.Message);
    }

    [Fact]
    public async Task Login_DeactivatedUser_IsForbidden()
    {
        var u = (await Svc.RegisterAsync("User One", "one@c.test", "Passw0rdX")).Value!;
        u.IsActive = false; Db.SaveChanges();
        Assert.Equal(ErrorKind.Forbidden, (await Svc.LoginAsync("one@c.test", "Passw0rdX")).Kind);
    }
}
