using CampusEvents.Core.Models;
using CampusEvents.Core.Services;

namespace CampusEvents.Tests;

/// <summary>The rules of signing up.</summary>
public class AuthServiceTests
{
    [Fact]
    public async Task Password_Must_Contain_A_Letter_And_A_Digit()
    {
        using var test = new TestDb();
        var service = new AuthService(test.Db);

        var result = await service.RegisterAsync("Salma Ali", "salma@campus.test", "onlyletters", "Student");

        Assert.False(result.Success);
        Assert.Equal("Password must be 8+ characters with a letter and a digit.", result.FieldErrors["Password"]);
    }
}
