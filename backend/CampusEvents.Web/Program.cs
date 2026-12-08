using CampusEvents.Data;
using CampusEvents.Core.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

// ---------------------------------------------------------------------------
// Campus Events & Activities Platform - ASP.NET Core 8 MVC
//
// Two folders sit next to each other at the top of the repository:
//   front/    the pages: plain HTML, CSS, JavaScript and photos
//   backend/  three projects, and the dependencies point one way only:
//               CampusEvents.Core  entities, request models, business rules and services
//               CampusEvents.Data  the DbContext, the migrations and the seed data (uses Core)
//               CampusEvents.Web   this project: the controllers and this wiring (uses Data)
//
// The pages call the controllers with fetch() and the controllers answer JSON.
// This file is only the wiring: the front folder, the database, the services,
// the login cookie and the routes.
// ---------------------------------------------------------------------------

var builder = WebApplication.CreateBuilder(args);

// 1. The pages are in the front folder, next to this backend folder.
var frontFolder = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "..", "..", "front"));
if (!Directory.Exists(frontFolder))
    throw new InvalidOperationException(
        $"The front folder was not found at {frontFolder}. Start the app from the repository root with: dotnet run --project backend/CampusEvents.Web");

var frontFiles = new PhysicalFileProvider(frontFolder);

// 2. Database: SQL Server. The connection string lives in appsettings.json.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing. See README.md.");
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));

// The services in CampusEvents.Core ask for the EF Core DbContext, not for AppDbContext
// (Core does not know about Data). This line says which context they get.
builder.Services.AddScoped<DbContext>(provider => provider.GetRequiredService<AppDbContext>());

// 3. Services: they live in CampusEvents.Core, one class per responsibility.
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<EventService>();
builder.Services.AddScoped<RegistrationService>();
builder.Services.AddScoped<AdminService>();

// 4. MVC controllers. They return JSON because the frontend is plain JavaScript.
builder.Services.AddControllersWithViews()
    .AddJsonOptions(options => options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase);

// 5. Swagger: a page that lists every endpoint, so the API can be read and tried by hand.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options => options.SwaggerDoc("v1", new() { Title = "Campus Events API", Version = "v1" }));

// 6. Login with a cookie: the browser keeps it and sends it with every fetch().
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.LoginPath = "/login.html";
        // The pages talk JSON, so a signed-out request must get 401, not a redirect to a login page.
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

// Create or update the database from the migrations, then insert the roles, the categories,
// the admin account and (unless DemoData:Enabled is false) the sample events.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();

    // The demo data settings come from appsettings.json; Data receives them as a plain object.
    var demoData = app.Configuration.GetSection("DemoData").Get<DemoDataSettings>()
                   ?? new DemoDataSettings(true, null, null, null, null);
    await DbInitializer.SeedAsync(db, demoData);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(new { error = "Something went wrong." });
    }));
    app.UseHsts();
}

// "/" opens front/index.html, and the css, js and images are served from the same folder.
app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = frontFiles });
app.UseStaticFiles(new StaticFileOptions { FileProvider = frontFiles });

// The endpoint list, at /swagger.
app.UseSwagger();
app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "Campus Events API v1"));

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
