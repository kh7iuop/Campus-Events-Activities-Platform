using CampusEvents.Web.Data;
using CampusEvents.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

// The frontend (static files) lives in /frontend/public at the repo root. When the app is published, wwwroot is used.
static string? FindFrontendPublic()
{
    foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        for (var dir = new DirectoryInfo(start); dir != null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "frontend", "public");
            if (Directory.Exists(candidate)) return candidate;
        }
    return null;
}
var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, WebRootPath = FindFrontendPublic() });

// ---- Configuration (secrets come from appsettings / user-secrets / env vars, never hard-coded) ----
var provider = builder.Configuration["DatabaseProvider"] ?? "SqlServer";
var connection = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing. See README.");

builder.Services.AddDbContext<AppDbContext>(o =>
{
    if (provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase)) o.UseSqlite(connection);
    else o.UseSqlServer(connection);
});

// ---- One backend: API controllers call services (business rules), services use the DbContext (EF Core) ----
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IEventService, EventService>();
builder.Services.AddScoped<IRegistrationService, RegistrationService>();
builder.Services.AddScoped<IAdminService, AdminService>();

builder.Services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c => c.SwaggerDoc("v1", new() { Title = "Campus Events API", Version = "v1" }));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Strict;
        // The frontend is plain HTML + fetch(), so the API answers 401/403 as JSON status codes (no HTML redirect)
        o.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = 401; return Task.CompletedTask; };
        o.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = 403; return Task.CompletedTask; };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase)) await db.Database.EnsureCreatedAsync();
    else await db.Database.MigrateAsync();
    // No password default in code: it comes from configuration (user-secrets / env var / appsettings).
    // appsettings.Development.json carries a demo value so `dotnet run` works out of the box in Development.
    var adminPassword = app.Configuration["Seed:AdminPassword"];
    if (string.IsNullOrWhiteSpace(adminPassword))
        throw new InvalidOperationException(
            "Seed:AdminPassword is not configured. Run: dotnet user-secrets set \"Seed:AdminPassword\" \"<password>\" " +
            "or set the environment variable Seed__AdminPassword. See README > Environment variables.");
    await DbSeeder.SeedAsync(db, app.Configuration.GetValue("Seed:SampleData", true), adminPassword);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler(a => a.Run(async ctx => { ctx.Response.StatusCode = 500; await ctx.Response.WriteAsJsonAsync(new { error = "Something went wrong." }); }));
    app.UseHsts();
}
else
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Campus Events API v1"));
}

app.UseDefaultFiles();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

public partial class Program { }
