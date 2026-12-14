using keymaster.BgWorkers;
using keymaster.Data;
using keymaster.Data.Seeds;
using keymaster.Infrastructure.Authentication;
using keymaster.Infrastructure.ErrorHandling;
using keymaster.Infrastructure.Logging;
using keymaster.Infrastructure.Time;
using keymaster.Repositories.Health;
using keymaster.Repositories.Health.Interfaces;
using keymaster.Repositories.Logs;
using keymaster.Repositories.Logs.Interfaces;
using keymaster.Repositories.Users;
using keymaster.Repositories.Users.Dtos;
using keymaster.Repositories.Users.Interfaces;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);

// Serilog og log-database (logging.md)
var logDatabaseSettings = new LogDatabaseSettings(builder.Environment.ContentRootPath);
Directory.CreateDirectory(Path.GetDirectoryName(logDatabaseSettings.DatabasePath)!);
builder.Services.AddSingleton(logDatabaseSettings);
builder.Host.UseSerilog((_, _, loggerConfiguration) => loggerConfiguration
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.SQLite(
        sqliteDbPath: logDatabaseSettings.DatabasePath,
        tableName: LogDatabaseSettings.TableName,
        storeTimestampInUtc: true,
        maxDatabaseSize: LogDatabaseSettings.SinkMaxSizeMegabytes,
        rollOver: false));

// Views i views/ (små bogstaver) og anti-forgery på alle formularer (views.md)
builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.Configure<RazorViewEngineOptions>(options =>
{
    options.ViewLocationFormats.Clear();
    options.ViewLocationFormats.Add("/views/{1}/{0}" + RazorViewEngine.ViewExtension);
    options.ViewLocationFormats.Add("/views/Shared/{0}" + RazorViewEngine.ViewExtension);
});

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddHttpClient();

// Tid: forretningslogik bruger TimeProvider, så testene kan styre tiden.
builder.Services.AddSingleton(TimeProvider.System);

// Visning af tidspunkter i KeyMaster:TimeZone (standard Europe/Copenhagen). Alt gemmes i UTC.
builder.Services.AddSingleton<DisplayTimeZone>();

// app.db (dbcontext.md). Data Source er relativ i appsettings og gøres absolut ud fra ContentRootPath.
var appDb = new SqliteConnectionStringBuilder(builder.Configuration.GetConnectionString("Default") ?? "Data Source=app_dbs/app.db");
appDb.DataSource = Path.Combine(builder.Environment.ContentRootPath, appDb.DataSource);
Directory.CreateDirectory(Path.GetDirectoryName(appDb.DataSource)!);
builder.Services.AddDbContext<KeyMasterDbContext>(options => options.UseSqlite(appDb.ToString()));

// Authentication (authentication.md): cookie-login
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.Name = "keymaster.auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.EventsType = typeof(UserCookieEvents);
    });

builder.Services.AddScoped<UserCookieEvents>();

builder.Services.AddAuthorization(options =>
{
    // Alt kræver login, medmindre det har [AllowAnonymous].
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();

    options.AddPolicy(AuthorizationPolicies.AdminOnly, policy =>
        policy.RequireRole(UserClaimTypes.AdminRole));
});

// Repositories
builder.Services.AddScoped<ILogRepository, LogRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IHealthRepository, HealthRepository>();

// Managers

// Eksterne services

// Workers
builder.Services.AddHostedService<LogCleanupWorker>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<KeyMasterDbContext>();
    await dbContext.Database.MigrateAsync();
    await DataSeeder.SeedAsync(dbContext);

    // Første administrator fra Users:InitialAdmin, kun når tabellen Users er tom (cookieauth.md)
    var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
    var initialAdminUserName = app.Configuration["Users:InitialAdmin:UserName"];
    var initialAdminPassword = app.Configuration["Users:InitialAdmin:Password"];
    if (!string.IsNullOrWhiteSpace(initialAdminUserName) && !string.IsNullOrWhiteSpace(initialAdminPassword) &&
        !await userRepository.AnyAsync())
    {
        await userRepository.CreateAsync(new CreateUserDto
        {
            UserName = initialAdminUserName,
            DisplayName = initialAdminUserName,
            Password = initialAdminPassword,
            IsAdmin = true
        });
    }
}

// Websider får fejlsiden. GlobalExceptionHandler logger, så middlewaren skal ikke logge en gang til.
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    ExceptionHandlingPath = "/Home/Error",
    SuppressDiagnosticsCallback = _ => true
});

// Tomme 4xx/5xx-svar viser statussiden
app.UseStatusCodePagesWithReExecute("/Home/Status/{0}");

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// Statiske filer fra wwwroot/ (anonymt, så login-siden har sit css) og standard-routen
app.MapStaticAssets().AllowAnonymous();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
