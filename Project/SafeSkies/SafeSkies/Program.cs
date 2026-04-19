using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.EntityFrameworkCore;
using SafeSkies.Models;
using SafeSkies.Services;
using SafeSkies.Hubs;
using SafeSkies.Background;

var builder = WebApplication.CreateBuilder(args);

// Database connection
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Identity setup
builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.AddControllersWithViews();

// HttpClient for external APIs and geocoding
builder.Services.AddHttpClient();

// Register GeocodingService
builder.Services.AddScoped<SafeSkies.Services.GeocodingService>();

// Add in-memory cache for geocoding results
builder.Services.AddMemoryCache();

// External authentication (Google)
builder.Services.AddAuthentication()
    .AddGoogle(googleOptions =>
    {
        googleOptions.ClientId = builder.Configuration["Authentication:Google:ClientId"];
        googleOptions.ClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
        googleOptions.ClaimActions.MapJsonKey("urn:google:picture", "picture", "url");
        googleOptions.SaveTokens = true;
    });

// ✅ Register WeatherServices
builder.Services.AddScoped<WeatherServices>();

// ✅ Register SMS Services
builder.Services.AddScoped<SmsService>();
builder.Services.AddScoped<WeatherAlertSmsService>();

// ✅ Add SignalR service
builder.Services.AddSignalR();

// ✅ Register background services
builder.Services.AddHostedService<WeatherUpdateService>();
builder.Services.AddHostedService<AlertCleanupService>();

var app = builder.Build();

// Redirect HTTP to HTTPS
app.UseHttpsRedirection();

// Enable access to wwwroot files
app.UseStaticFiles();

// Routing must be enabled before auth
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// ✅ Map the SignalR hub
app.MapHub<WeatherHub>("/weatherHub");

// Routes
app.MapControllerRoute(
    name: "account",
    pattern: "{controller=Account}/{action=Login}/{id?}");

app.MapControllerRoute(
    name: "home",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();