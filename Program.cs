using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SmartGear_Online.Data;
using SmartGear_Online.Filters;
using SmartGear_Online.Hubs;
using SmartGear_Online.Middleware;
using SmartGear_Online.Models;
using SmartGear_Online.Repositories;
using SmartGear_Online.Services;
using System;
using System.IO;


var builder = WebApplication.CreateBuilder(args);

// ============================================================================
// QUESTION 2: SERVICE CONFIGURATION
// ============================================================================

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("SmartGearConnection"),
        sqlOptions => sqlOptions
            .EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(30),
                errorNumbersToAdd: null)));

// ============================================================================
// QUESTION 10.4: IDENTITY
// ============================================================================

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 8;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequiredUniqueChars = 1;

    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;

    options.User.RequireUniqueEmail = true;
    options.User.AllowedUserNameCharacters =
        "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";

    options.SignIn.RequireConfirmedEmail = false;
    options.SignIn.RequireConfirmedPhoneNumber = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// ============================================================================
// ORDER SETTINGS
// ============================================================================

builder.Services.Configure<OrderSettings>(builder.Configuration.GetSection("OrderSettings"));
builder.Services.Configure<DiscountSettings>(builder.Configuration.GetSection("Discounts"));
builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection("Email"));

// ============================================================================
// QUESTION 10.4: COOKIE AUTHENTICATION
// ============================================================================

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.Name = ".SmartGear.Auth";
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.SlidingExpiration = true;
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.MaxAge = TimeSpan.FromDays(7);
});

// ============================================================================
// QUESTION 10.4: AUTHORIZATION POLICIES
// ============================================================================

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
    options.AddPolicy("CustomerOnly", policy => policy.RequireRole("Customer", "Admin"));
    options.AddPolicy("AuthenticatedUsers", policy => policy.RequireAuthenticatedUser());
    options.AddPolicy("CanManageProducts", policy =>
        policy.RequireAssertion(context =>
            context.User.IsInRole("Admin") ||
            context.User.HasClaim(c => c.Type == "CanManageProducts" && c.Value == "true")));
});

// ============================================================================
// DEPENDENCY INJECTION
// ============================================================================

builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddSingleton<IPaymentGateway, SimulatedPaymentGateway>();
builder.Services.AddSingleton<IEmailQueue, EmailQueue>();
builder.Services.AddHostedService<EmailWorker>();
builder.Services.AddScoped<LoggingActionFilter>();
builder.Services.AddScoped<GlobalExceptionFilter>();
builder.Services.AddHttpContextAccessor();

// ============================================================================
// PERFORMANCE &amp; REAL-TIME
// ============================================================================

builder.Services.AddMemoryCache();
builder.Services.AddSignalR(options =>
{
    options.EnableDetailedErrors = builder.Environment.IsDevelopment();
    options.MaximumReceiveMessageSize = 102400;
    options.StreamBufferCapacity = 10;
});
builder.Services.AddResponseCaching();

// ============================================================================
// MVC &amp; RAZOR PAGES
// ============================================================================

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<GlobalExceptionFilter>();
    options.Filters.Add<LoggingActionFilter>();
    options.CacheProfiles.Add("Default", new Microsoft.AspNetCore.Mvc.CacheProfile
    {
        Duration = 60,
        Location = Microsoft.AspNetCore.Mvc.ResponseCacheLocation.Any
    });
    options.CacheProfiles.Add("Never", new Microsoft.AspNetCore.Mvc.CacheProfile
    {
        Location = Microsoft.AspNetCore.Mvc.ResponseCacheLocation.None,
        NoStore = true
    });
});

builder.Services.AddRazorPages();

// ============================================================================
// SWAGGER / OPENAPI — documents the /api/products REST endpoint (dev only)
// ============================================================================

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddApplicationInsightsTelemetry();

// ============================================================================
// SESSION
// ============================================================================

// Distributed cache: Redis when a connection string is provided (enables
// multi-instance session scale); falls back to in-memory otherwise. Session
// consumes whichever IDistributedCache is registered below.
var redisConnection = builder.Configuration.GetConnectionString("Redis");
if (!string.IsNullOrEmpty(redisConnection))
{
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = redisConnection;
    });
}

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.Name = ".SmartGear.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
});

// ============================================================================
// RATE LIMITING — protects login/register/cart endpoints from brute force
// ============================================================================

builder.Services.AddRateLimiter(rateLimiterOptions =>
{
    rateLimiterOptions.AddFixedWindowLimiter("login", options =>
    {
        options.Window = TimeSpan.FromMinutes(1);
        options.PermitLimit = 10;
        options.QueueLimit = 0;
    });

    rateLimiterOptions.AddFixedWindowLimiter("api", options =>
    {
        options.Window = TimeSpan.FromMinutes(1);
        options.PermitLimit = 120;
        options.QueueLimit = 0;
    });

    rateLimiterOptions.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

// ============================================================================
// CORS — configured origins only (never AllowAnyOrigin with credentials).
// Relevant for the /api/products endpoint and SignalR hubs if called
// cross-origin; same-origin MVC traffic is unaffected.
// ============================================================================

builder.Services.AddCors(options =>
{
    var allowedOrigins = builder.Configuration
        .GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();

    options.AddPolicy("AllowedOrigins", policy =>
    {
        if (allowedOrigins.Length > 0)
            policy.WithOrigins(allowedOrigins);
        else
            policy.AllowAnyOrigin(); // dev fallback only; restrict in production

        policy.AllowAnyHeader();
        policy.AllowAnyMethod();
    });
});

// ============================================================================
// HEALTH CHECKS — /health endpoint for load balancer / uptime monitoring
// ============================================================================

builder.Services.AddHealthChecks()
    .AddDbContextCheck<ApplicationDbContext>("database");

// ============================================================================
// DATA PROTECTION — persist key ring to disk so auth cookies survive
// redeploy/restart (critical in Azure App Service where %TEMP% is wiped).
// ============================================================================

var dataProtectionFolder = Path.Combine(
    builder.Environment.ContentRootPath, "App_Data", "DataProtection-Keys");
Directory.CreateDirectory(dataProtectionFolder);

builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionFolder))
    .SetApplicationName("SmartGear_Online");

// ============================================================================
// LOGGING — structured console logging with correlation-aware formatting
// ============================================================================

builder.Services.AddLogging(config =>
{
    config.ClearProviders();
    config.AddConsole();
    config.AddDebug();
    config.AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.Warning);
});

var app = builder.Build();

// ============================================================================
// QUESTION 10.4: SEED ROLES AND ADMIN USER
// ============================================================================

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var startupLogger = services.GetRequiredService<ILogger<Program>>();

    try
    {
        // FIX: apply pending EF Core migrations automatically on startup (opt-out
        // via Database:AutoMigrate=false so production can run migrations as an
        // explicit release step instead of on every instance restart).
        var context = services.GetRequiredService<ApplicationDbContext>();
        var autoMigrate = app.Configuration.GetValue<bool>("Database:AutoMigrate", true);
        if (autoMigrate)
        {
            await context.Database.MigrateAsync();
        }

        await SeedRolesAndAdminAsync(services, app.Configuration);
    }
    catch (Exception ex)
    {
        // FIX: a database problem (bad connection string, firewall blocking
        // Azure App Service, DB not reachable yet) must NOT take the whole
        // site down. Log it and let the app keep starting; pages that don't
        // touch the database will still work, and the real error is visible
        // in the App Service log stream instead of a bare 500.30.
        startupLogger.LogError(ex, "Database migration/seeding failed during startup.");
    }
}

// ============================================================================
// MIDDLEWARE PIPELINE
// ============================================================================

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Security headers are applied as early as possible so they cover EVERY
// response — including static files and redirects — not just controller output.
app.UseMiddleware<SecurityHeadersMiddleware>();

// Correlation ID — must be early so all downstream logging carries it.
app.UseMiddleware<CorrelationIdMiddleware>();

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseCors("AllowedOrigins");
app.UseSession();
app.UseResponseCaching();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
// FIX: class name corrected after renaming RequestPathLoggingMidddleware to RequestPathLoggingMiddleware
app.UseRequestPathLogging();

// ============================================================================
// ROUTING
// ============================================================================

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "admin",
    pattern: "admin/{controller=Admin}/{action=Dashboard}/{id?}");

app.MapRazorPages();
app.MapHub<ChatHub>("/chathub");
app.MapHub<InventoryHub>("/inventoryhub");

// Health check endpoint for load balancer / uptime monitoring
app.MapHealthChecks("/health");

// Swagger UI documents the /api/products REST API (development only)
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.Run();

// ============================================================================
// SEED ADMIN - password read from config, never hardcoded in source
// HOW TO SET THE SECRET (run once in the project folder):
//   dotnet user-secrets init
//   dotnet user-secrets set "SeedAdmin:Password" "<YourStrongPassword>"
// ============================================================================

async Task SeedRolesAndAdminAsync(IServiceProvider serviceProvider,
                                   IConfiguration configuration)
{
    var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    string[] roles = { "Admin", "Customer" };

    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            await roleManager.CreateAsync(new IdentityRole(role));
            Console.WriteLine("Role '" + role + "' created successfully.");
        }
    }

    var adminEmail = "admin@smartgear.com";
    var adminUser = await userManager.FindByEmailAsync(adminEmail);

    if (adminUser == null)
    {
        // FIX: password is now read from user-secrets / environment config,
        // not hardcoded in source code.
        var adminPassword = configuration["SeedAdmin:Password"];

        if (string.IsNullOrEmpty(adminPassword))
        {
            Console.WriteLine("WARNING: SeedAdmin:Password is not configured.");
            Console.WriteLine("Run: dotnet user-secrets set \"SeedAdmin:Password\" \"<YourStrongPassword>\"");
            return;
        }

        adminUser = new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            FullName = "System Administrator",
            EmailConfirmed = true,
            DateRegistered = DateTime.UtcNow,
            IsActive = true
        };

        var result = await userManager.CreateAsync(adminUser, adminPassword);

        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(adminUser, "Admin");
            Console.WriteLine("Admin user created successfully.");
        }
        else
        {
            foreach (var error in result.Errors)
            {
                Console.WriteLine("Error creating admin: " + error.Description);
            }
        }
    }
}
