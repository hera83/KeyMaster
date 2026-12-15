using keymaster.BgWorkers;
using keymaster.Managers.Documentation;
using keymaster.Managers.Documentation.Interfaces;
using keymaster.Repositories.ApiDocuments;
using keymaster.Repositories.ApiDocuments.Interfaces;
using keymaster.Services.OpenApiDocs;
using keymaster.Services.OpenApiDocs.Interfaces;
using keymaster.Data;
using keymaster.Data.Models;
using keymaster.Data.Seeds;
using keymaster.Infrastructure.Audit;
using keymaster.Infrastructure.Authentication;
using keymaster.Infrastructure.ErrorHandling;
using keymaster.Infrastructure.Logging;
using keymaster.Infrastructure.Outbound;
using keymaster.Infrastructure.Secrets;
using keymaster.Infrastructure.Security;
using keymaster.Infrastructure.Settings;
using keymaster.Infrastructure.Time;
using keymaster.Infrastructure.Workers;
using keymaster.Managers.Keys;
using keymaster.Managers.Keys.Interfaces;
using keymaster.Managers.Health;
using keymaster.Managers.Health.Interfaces;
using keymaster.Managers.KeySync;
using keymaster.Managers.KeySync.Interfaces;
using keymaster.Managers.Mcp;
using keymaster.Managers.Mcp.Interfaces;
using keymaster.Managers.Monitoring;
using keymaster.Managers.Monitoring.Interfaces;
using keymaster.Managers.Services;
using keymaster.Managers.Services.Interfaces;
using keymaster.Managers.TwoFactor;
using keymaster.Managers.TwoFactor.Interfaces;
using keymaster.Repositories.AllowedDestinations;
using keymaster.Repositories.AllowedDestinations.Interfaces;
using keymaster.Repositories.AuditEntries;
using keymaster.Repositories.AuditEntries.Interfaces;
using keymaster.Repositories.Consumers;
using keymaster.Repositories.Consumers.Interfaces;
using keymaster.Repositories.Health;
using keymaster.Repositories.Health.Interfaces;
using keymaster.Repositories.KeyMetadataEntries;
using keymaster.Repositories.KeyMetadataEntries.Interfaces;
using keymaster.Repositories.Leases;
using keymaster.Repositories.Leases.Interfaces;
using keymaster.Repositories.Logs;
using keymaster.Repositories.Logs.Interfaces;
using keymaster.Repositories.McpCatalogSnapshots;
using keymaster.Repositories.McpCatalogSnapshots.Interfaces;
using keymaster.Repositories.McpToolTests;
using keymaster.Repositories.McpToolTests.Interfaces;
using keymaster.Repositories.MonitorChecks;
using keymaster.Repositories.MonitorChecks.Interfaces;
using keymaster.Repositories.RemoteKeys;
using keymaster.Repositories.RemoteKeys.Interfaces;
using keymaster.Repositories.Secrets;
using keymaster.Repositories.Secrets.Interfaces;
using keymaster.Repositories.Services;
using keymaster.Repositories.Services.Interfaces;
using keymaster.Repositories.SyncRuns;
using keymaster.Repositories.SyncRuns.Interfaces;
using keymaster.Repositories.UserServiceScopes;
using keymaster.Repositories.UserServiceScopes.Interfaces;
using keymaster.Repositories.Users;
using keymaster.Repositories.Users.Dtos;
using keymaster.Repositories.Users.Interfaces;
using keymaster.Repositories.WorkerHeartbeats;
using keymaster.Repositories.WorkerHeartbeats.Interfaces;
using keymaster.Services.HttpMonitor;
using keymaster.Services.HttpMonitor.Interfaces;
using keymaster.Services.McpMonitor;
using keymaster.Services.McpMonitor.Interfaces;
using keymaster.Services.KeyController;
using keymaster.Services.KeyController.Interfaces;
using keymaster.Managers.Alarms;
using keymaster.Managers.Alarms.Interfaces;
using keymaster.Managers.Incidents;
using keymaster.Managers.Incidents.Interfaces;
using keymaster.Repositories.AlarmRules;
using keymaster.Repositories.AlarmRules.Interfaces;
using keymaster.Repositories.Incidents;
using keymaster.Repositories.Incidents.Interfaces;
using keymaster.Repositories.MaintenanceWindows;
using keymaster.Repositories.MaintenanceWindows.Interfaces;
using keymaster.Managers.Mail;
using keymaster.Managers.Mail.Interfaces;
using keymaster.Managers.Notifications;
using keymaster.Managers.Notifications.Interfaces;
using keymaster.Managers.Dashboard;
using keymaster.Managers.Dashboard.Interfaces;
using keymaster.Managers.Retention;
using keymaster.Managers.Settings;
using keymaster.Managers.Settings.Interfaces;
using keymaster.Managers.Retention.Interfaces;
using keymaster.Repositories.EmailTemplates;
using keymaster.Repositories.EmailTemplates.Interfaces;
using keymaster.Repositories.NotificationJobs;
using keymaster.Repositories.NotificationJobs.Interfaces;
using keymaster.Repositories.NotificationProfiles;
using keymaster.Repositories.NotificationProfiles.Interfaces;
using keymaster.Repositories.OutboxEvents;
using keymaster.Repositories.OutboxEvents.Interfaces;
using keymaster.Repositories.SmtpConfigurations;
using keymaster.Repositories.SmtpConfigurations.Interfaces;
using keymaster.Repositories.SystemSettings;
using keymaster.Repositories.SystemSettings.Interfaces;
using keymaster.Services.Smtp;
using keymaster.Services.Smtp.Interfaces;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting.WindowsServices;
using Microsoft.Extensions.Options;
using Serilog;
using Serilog.Events;
using System.Threading.RateLimiting;

// Som Windows-tjeneste er arbejdsmappen System32. Content root er så programmappen, så app_dbs/ og app_files/ ligger dér.
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = WindowsServiceHelpers.IsWindowsService() ? AppContext.BaseDirectory : null
});

// Kører som Windows-tjeneste, når tjenesteadministratoren starter programmet (sc.exe create), og gør ellers ingenting.
builder.Host.UseWindowsService();

// Kestrel skal ikke fortælle, hvilken server der svarer.
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

// Serilog og log-database (logging.md)
var logDatabaseSettings = new LogDatabaseSettings(builder.Environment.ContentRootPath);
Directory.CreateDirectory(Path.GetDirectoryName(logDatabaseSettings.DatabasePath)!);
builder.Services.AddSingleton(logDatabaseSettings);
builder.Host.UseSerilog((_, _, loggerConfiguration) => loggerConfiguration
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
    .MinimumLevel.Override("System.Net.Http.HttpClient", LogEventLevel.Warning)   // Ellers logges hvert udgående kald.
    .Enrich.FromLogContext()
    .Enrich.With<RedactingEnricher>()   // Secrets i log-værdier redigeres, før de skrives (SecretRedactor).
    .WriteTo.Console()
    .WriteTo.SQLite(
        sqliteDbPath: logDatabaseSettings.DatabasePath,
        tableName: LogDatabaseSettings.TableName,
        storeTimestampInUtc: true,
        maxDatabaseSize: LogDatabaseSettings.SinkMaxSizeMegabytes,
        rollOver: false));

// Views i views/ (små bogstaver) og anti-forgery på alle formularer (views.md)
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());

    // Danske beskeder, når en værdi ikke kan bindes (fx en ukendt rolle), i stedet for .NET's engelske standardtekster.
    var messages = options.ModelBindingMessageProvider;
    messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"Værdien '{value}' er ikke gyldig for {field}.");
    messages.SetUnknownValueIsInvalidAccessor(field => $"Værdien er ikke gyldig for {field}.");
    messages.SetValueIsInvalidAccessor(value => $"Værdien '{value}' er ikke gyldig.");
    messages.SetValueMustBeANumberAccessor(field => $"{field} skal være et tal.");
    messages.SetValueMustNotBeNullAccessor(value => $"Værdien '{value}' er ikke gyldig.");
    messages.SetMissingBindRequiredValueAccessor(field => $"{field} mangler.");
    messages.SetMissingKeyOrValueAccessor(() => "En værdi mangler.");
    messages.SetMissingRequestBodyRequiredValueAccessor(() => "Formularen er tom.");
    messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"Værdien '{value}' er ikke gyldig.");
    messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Værdien er ikke gyldig.");
    messages.SetNonPropertyValueMustBeANumberAccessor(() => "Feltet skal være et tal.");
});
builder.Services.Configure<RazorViewEngineOptions>(options =>
{
    options.ViewLocationFormats.Clear();
    options.ViewLocationFormats.Add("/views/{1}/{0}" + RazorViewEngine.ViewExtension);
    options.ViewLocationFormats.Add("/views/Shared/{0}" + RazorViewEngine.ViewExtension);
});

// Alle KeyMasters cookies er HttpOnly og har SameSite. Login-cookierne er altid Secure uden for Development.
// Anti-forgery og TempData får egne navne og er Secure over https (standarden er aldrig Secure). Always ville give en fejlside
// i stedet for login-siden over http, fordi anti-forgery så kaster (sikkerhedsreview i step 18).
var cookieSecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = "keymaster.af";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});
builder.Services.Configure<CookieTempDataProviderOptions>(options =>
{
    options.Cookie.Name = "keymaster.tempdata";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Systemindstillinger (infrastructure/Settings): standarder fra appsettings med de gemte værdier fra Administration ovenpå.
// Singleton med cache. Indstillingerne gælder uden genstart.
builder.Services.AddSingleton<SystemSettingsProvider>();

// Secret store (infrastructure/Secrets): AES-256-GCM med nøglen fra SecretStore:EncryptionKey. Appen starter ikke uden en gyldig nøgle.
builder.Services.AddSingleton(SecretKeyRing.FromConfiguration(builder.Configuration));
builder.Services.AddSingleton<SecretProtector>();

// Data Protection-nøglerne (login-cookien, mellemtrinnet og anti-forgery) gemmes i app_dbs/dataprotection-keys, så login overlever
// en genstart og en IIS-genbrug, også uden brugerprofil, og deles af instanser med samme content root. De krypteres med secret store
// (SecretStoreXmlEncryptor), så en kopi af mappen ikke kan bruges uden SecretStore:EncryptionKey (sikkerhedsreview i step 18).
var dataProtectionKeys = Path.Combine(builder.Environment.ContentRootPath, "app_dbs", "dataprotection-keys");
Directory.CreateDirectory(dataProtectionKeys);
builder.Services.AddDataProtection()
    .SetApplicationName("keymaster")
    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeys));
// KeyManagementOptions skrives fuldt ud, fordi IKeyManager også findes i KeyMasters egne managers.
builder.Services.AddOptions<Microsoft.AspNetCore.DataProtection.KeyManagement.KeyManagementOptions>()
    .Configure<SecretProtector>((options, protector) => options.XmlEncryptor = new SecretStoreXmlEncryptor(protector));

// Udgående kald (infrastructure/Outbound): SSRF-beskyttelse og én HttpClient pr. formål (OutboundClients).
// Kald til services går altid gennem disse klienter og aldrig gennem en almindelig HttpClient.
builder.Services.AddHttpClient();
builder.Services.AddSingleton<OutboundPolicySettings>();
builder.Services.AddSingleton<IHostResolver, DnsHostResolver>();
builder.Services.AddSingleton<OutboundPolicy>();
builder.Services.AddSingleton<OutboundProbe>();
builder.Services.AddSingleton<OutboundTlsInspector>();
foreach (var outbound in OutboundClients.All)
{
    builder.Services.AddHttpClient(outbound.Name, client =>
        {
            client.Timeout = outbound.Timeout;
            client.MaxResponseContentBufferSize = outbound.MaxResponseBytes;
        })
        .ConfigurePrimaryHttpMessageHandler(services => OutboundHttpHandlerFactory.Create(services.GetRequiredService<OutboundPolicy>(), outbound.Purpose))
        .AddHttpMessageHandler(services => new OutboundPolicyHandler(services.GetRequiredService<OutboundPolicy>(), outbound.Purpose));
}

builder.Services.AddHttpContextAccessor();

// Reverse proxy (infrastructure/Security): X-Forwarded-For og X-Forwarded-Proto bruges kun fra proxyerne og nettene i
// ReverseProxy:KnownProxies og ReverseProxy:KnownNetworks, fx i Docker, hvor proxyen afslutter https. Så tæller login-begrænsningen
// pr. klient og ikke pr. proxy. Er intet sat, bruges forwarded headers ikke.
var reverseProxy = ReverseProxySettings.From(builder.Configuration);
builder.Services.Configure<ForwardedHeadersOptions>(reverseProxy.ApplyTo);

// Login-begrænsning (infrastructure/Security): pr. IP-adresse med rate limiteren og pr. brugernavn med LoginThrottle.
var loginRateLimit = LoginRateLimitSettings.From(builder.Configuration);
builder.Services.AddSingleton(loginRateLimit);
builder.Services.AddSingleton<LoginThrottle>();
builder.Services.AddRateLimiter(options =>
{
    // Tomt 429-svar: statussiden viser "For mange forsøg".
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(LoginRateLimitSettings.PolicyName, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "ukendt",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = loginRateLimit.PerIpPermitLimit,
                Window = TimeSpan.FromSeconds(loginRateLimit.PerIpWindowSeconds),
                QueueLimit = 0
            }));
    options.OnRejected = (context, _) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();
        }

        context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("LoginRateLimit")
            .LogWarning("Login rate limit per IP address reached");
        return ValueTask.CompletedTask;
    };
});

// Tid: forretningslogik bruger TimeProvider, så testene kan styre tiden.
builder.Services.AddSingleton(TimeProvider.System);

// Visning af tidspunkter i tidszonen fra Administration → Generelt (standard KeyMaster:TimeZone). Alt gemmes i UTC.
builder.Services.AddSingleton(sp => new DisplayTimeZone(sp.GetRequiredService<SystemSettingsProvider>()));

// Engangsvisning af rå nøgler efter Opret og Rotér: kun i hukommelsen, bundet til brugeren, i højst 2 minutter.
builder.Services.AddSingleton<OneTimeSecretStore>();

// app.db (dbcontext.md). Data Source er relativ i appsettings og gøres absolut ud fra ContentRootPath.
var appDb = new SqliteConnectionStringBuilder(builder.Configuration.GetConnectionString("Default") ?? "Data Source=app_dbs/app.db");
appDb.DataSource = Path.Combine(builder.Environment.ContentRootPath, appDb.DataSource);
Directory.CreateDirectory(Path.GetDirectoryName(appDb.DataSource)!);
builder.Services.AddDbContext<KeyMasterDbContext>(options => options.UseSqlite(appDb.ToString()));

// Totrinsbekræftelse og genbekræftelse (Administration → Sikkerhed, standard Security:RequireMfaForPrivilegedRoles og
// Security:ReauthenticationMinutes)
builder.Services.AddSingleton<MfaSettings>();

// Authentication (authentication.md): cookie-login og mellemtrin-cookien til login med totrinsbekræftelse
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.Name = "keymaster.auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = cookieSecurePolicy;
        options.SlidingExpiration = true;
        options.EventsType = typeof(UserCookieEvents);
    })
    .AddCookie(TwoFactorAuthentication.Scheme, options =>
    {
        // Viser kun, at adgangskoden var rigtig. Giver ingen adgang, gælder i 5 minutter og forlænges ikke.
        options.Cookie.Name = TwoFactorAuthentication.CookieName;
        options.Cookie.Path = "/Account";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = cookieSecurePolicy;
        options.ExpireTimeSpan = TwoFactorAuthentication.Lifetime;
        options.SlidingExpiration = false;
    });

builder.Services.AddScoped<UserCookieEvents>();

// Sessionens længde uden aktivitet kommer fra Administration → Sikkerhed (standard Security:SessionHours = 8). Indstillingerne
// bygges igen, når systemindstillingerne ændres (se app.Services nedenfor).
builder.Services.AddOptions<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme)
    .Configure<SystemSettingsProvider>((options, settings) =>
        options.ExpireTimeSpan = TimeSpan.FromHours(settings.Current.SessionHours));

builder.Services.AddAuthorization(options =>
{
    // Alt kræver login, medmindre det har [AllowAnonymous].
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();

    // Rollerne pr. policy står i AuthorizationPolicies.Roles. Fallback-policyen (logget ind) er Læseadgang.
    foreach (var (policyName, roles) in AuthorizationPolicies.Roles)
    {
        options.AddPolicy(policyName, policy => policy.RequireRole(roles));
    }

    // Adgang pr. service (resource-based): ServiceAccessHandler afgør den ud fra UserServiceScopes.
    options.AddPolicy(AuthorizationPolicies.ServiceAccess, policy => policy
        .RequireAuthenticatedUser()
        .AddRequirements(new ServiceAccessRequirement()));
});
builder.Services.AddScoped<ServiceAccess>();
builder.Services.AddScoped<IAuthorizationHandler, ServiceAccessHandler>();

// Repositories
builder.Services.AddScoped<ILogRepository, LogRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IHealthRepository, HealthRepository>();
builder.Services.AddScoped<IAuditEntryRepository, AuditEntryRepository>();
builder.Services.AddScoped<ISecretRepository, SecretRepository>();
builder.Services.AddScoped<IAllowedDestinationRepository, AllowedDestinationRepository>();
builder.Services.AddScoped<IServiceRepository, ServiceRepository>();
builder.Services.AddScoped<IUserServiceScopeRepository, UserServiceScopeRepository>();
builder.Services.AddScoped<IRemoteKeyRepository, RemoteKeyRepository>();
builder.Services.AddScoped<ISyncRunRepository, SyncRunRepository>();
builder.Services.AddScoped<ILeaseRepository, LeaseRepository>();
builder.Services.AddScoped<IConsumerRepository, ConsumerRepository>();
builder.Services.AddScoped<IKeyMetadataEntryRepository, KeyMetadataEntryRepository>();
builder.Services.AddScoped<IMonitorCheckRepository, MonitorCheckRepository>();
builder.Services.AddScoped<IWorkerHeartbeatRepository, WorkerHeartbeatRepository>();
builder.Services.AddScoped<IMcpCatalogSnapshotRepository, McpCatalogSnapshotRepository>();
builder.Services.AddScoped<IMcpToolTestRepository, McpToolTestRepository>();
builder.Services.AddScoped<IAlarmRuleRepository, AlarmRuleRepository>();
builder.Services.AddScoped<IIncidentRepository, IncidentRepository>();
builder.Services.AddScoped<IMaintenanceWindowRepository, MaintenanceWindowRepository>();
builder.Services.AddScoped<ISmtpConfigurationRepository, SmtpConfigurationRepository>();
builder.Services.AddScoped<IEmailTemplateRepository, EmailTemplateRepository>();
builder.Services.AddScoped<INotificationJobRepository, NotificationJobRepository>();
builder.Services.AddScoped<INotificationProfileRepository, NotificationProfileRepository>();
builder.Services.AddScoped<IOutboxEventRepository, OutboxEventRepository>();
builder.Services.AddScoped<IApiDocumentRepository, ApiDocumentRepository>();
builder.Services.AddScoped<ISystemSettingRepository, SystemSettingRepository>();

// Revisionsloggen (infrastructure/Audit): tværgående som ILogger
builder.Services.AddScoped<IAuditTrail, AuditTrail>();

// Managers
builder.Services.AddScoped<ITwoFactorManager, TwoFactorManager>();
builder.Services.AddScoped<IServiceManager, ServiceManager>();
builder.Services.AddScoped<IKeySyncManager, KeySyncManager>();
builder.Services.AddScoped<IKeyManager, KeyManager>();
builder.Services.AddScoped<IMonitoringManager, MonitoringManager>();
builder.Services.AddScoped<IMcpManager, McpManager>();
builder.Services.AddScoped<IHealthManager, HealthManager>();
builder.Services.AddScoped<IIncidentManager, IncidentManager>();
builder.Services.AddScoped<IAlarmManager, AlarmManager>();
builder.Services.AddScoped<IMailManager, MailManager>();
builder.Services.AddScoped<INotificationManager, NotificationManager>();
builder.Services.AddScoped<IDashboardManager, DashboardManager>();
builder.Services.AddScoped<IDocumentationManager, DocumentationManager>();
builder.Services.AddScoped<IRetentionManager, RetentionManager>();
builder.Services.AddScoped<ISettingsManager, SettingsManager>();

// Eksterne services
// KeyController-adapteren bruger den navngivne klient OutboundClients.KeyController (registreret ovenfor) og får
// forbindelsen pr. kald fra KeySyncManager og KeyManager, så den har ingen egen konfiguration.
builder.Services.AddScoped<IKeyControllerService, KeyControllerService>();
// HttpMonitor (REST og TLS) bruger klienten OutboundClients.Monitor og OutboundTlsInspector og får adresse og nøgle pr. kald.
builder.Services.AddScoped<IHttpMonitorService, HttpMonitorService>();
// McpMonitor (MCP-protokol, katalog og tool-test) bruger OutboundClients.Monitor via OutboundStreamingClient.
builder.Services.AddScoped<IMcpMonitorService, McpMonitorService>();
// Smtp (light uden HTTP, MailKit) sender én mail pr. kald. Forbindelsen og adgangskoden kommer pr. kald fra MailManager, og
// forbindelsen åbnes gennem OutboundPolicy med formålet Smtp.
builder.Services.AddScoped<ISmtpService, SmtpService>();
// OpenApiDocs henter OpenAPI-dokumenter med klienten OutboundClients.Docs. Adressen kommer pr. kald fra DocumentationManager.
builder.Services.AddScoped<IOpenApiDocsService, OpenApiDocsService>();

// Workers
// LogCleanupWorker passer den lokale log.db og kører altid. Workers:Enabled = false slår de øvrige baggrundsjob fra
// (testene og en ren web-instans, når en anden instans kører baggrundsjobbene).
builder.Services.AddSingleton<WorkerSettings>();
builder.Services.AddSingleton<MonitoringSettings>();
builder.Services.AddSingleton<MailSettings>();
builder.Services.AddHostedService<LogCleanupWorker>();
if (WorkerSettings.IsEnabled(builder.Configuration))
{
    builder.Services.AddHostedService<KeySyncWorker>();
    builder.Services.AddHostedService<MonitorSchedulerWorker>();
    builder.Services.AddHostedService<MonitorRetentionWorker>();
    builder.Services.AddHostedService<AlarmWorker>();
    builder.Services.AddHostedService<MailQueueWorker>();
    builder.Services.AddHostedService<ExpirySchedulerWorker>();
    builder.Services.AddHostedService<OutboxDispatcherWorker>();
    builder.Services.AddHostedService<RetentionWorker>();
}

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<KeyMasterDbContext>();
    await dbContext.Database.MigrateAsync();
    await DataSeeder.SeedAsync(dbContext);

    // Nødadgang: Security:EmergencyMfaReset nulstiller en administrators totrinsbekræftelse én gang (twofactor-manageren).
    // Koden logges aldrig. Fjern indstillingen igen, når administratoren er logget ind.
    var emergencyUserName = app.Configuration["Security:EmergencyMfaReset:UserName"];
    var emergencyCode = app.Configuration["Security:EmergencyMfaReset:Code"];
    if (!string.IsNullOrWhiteSpace(emergencyUserName) && !string.IsNullOrWhiteSpace(emergencyCode))
    {
        var emergencyResult = await scope.ServiceProvider.GetRequiredService<ITwoFactorManager>()
            .EmergencyResetAsync(emergencyUserName, emergencyCode);
        app.Logger.LogWarning("Security:EmergencyMfaReset for {UserName}: {Result}. Remove the setting when the administrator has signed in.",
            emergencyUserName, emergencyResult);
    }

    // Systemindstillingerne læses, når databasen er migreret. Ændres de, bygges login-cookiens indstillinger igen (sessionens længde).
    var systemSettings = scope.ServiceProvider.GetRequiredService<SystemSettingsProvider>();
    var cookieOptionsCache = scope.ServiceProvider.GetRequiredService<IOptionsMonitorCache<CookieAuthenticationOptions>>();
    systemSettings.Changed += () => cookieOptionsCache.TryRemove(CookieAuthenticationDefaults.AuthenticationScheme);
    await systemSettings.ReloadAsync();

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
            Role = UserRole.Administrator
        });
    }
}

// Bag en kendt reverse proxy: klientens adresse og skema fra X-Forwarded-For og X-Forwarded-Proto. Står først, så alt efter den
// (HSTS, cookies, https-omdirigering og login-begrænsningen) ser klienten og ikke proxyen.
if (reverseProxy.IsEnabled)
{
    app.UseForwardedHeaders();
    app.Logger.LogInformation("Forwarded headers are trusted from {ReverseProxies}", reverseProxy.Describe());
}

// Sikkerhedsheaders på alle svar, også fejl- og statussider (infrastructure/Security)
app.UseMiddleware<SecurityHeadersMiddleware>();

// Websider får fejlsiden. GlobalExceptionHandler logger, så middlewaren skal ikke logge en gang til.
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    ExceptionHandlingPath = "/Home/Error",
    SuppressDiagnosticsCallback = _ => true
});

// Tomme 4xx/5xx-svar viser statussiden
app.UseStatusCodePagesWithReExecute("/Home/Status/{0}");

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// Statiske filer fra wwwroot/ (anonymt, så login-siden har sit css) og standard-routen
app.MapStaticAssets().AllowAnonymous();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
