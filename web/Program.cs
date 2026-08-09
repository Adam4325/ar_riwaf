using AlRiwaf.Data;
using AlRiwaf.Web.Authorization;
using AlRiwaf.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddAlRiwafData(connectionString);
builder.Services.AddScoped<FileUploadService>();
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient<PrayerTimesService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("AlRiwaf-Web/1.0");
});
builder.Services.AddSingleton<IAuthorizationHandler, CanEditHandler>();

builder.Services.Configure<AlRiwaf.Web.Options.CloudflareTurnstileOptions>(
    builder.Configuration.GetSection(AlRiwaf.Web.Options.CloudflareTurnstileOptions.SectionName));
builder.Services.AddHttpClient<ITurnstileService, TurnstileService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(12);
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("CanEdit", policy =>
        policy.RequireAuthenticatedUser().AddRequirements(new CanEditRequirement()));
});

builder.Services.AddControllersWithViews();

var app = builder.Build();

try
{
    await app.Services.InitializeDatabaseAsync();
}
catch (Exception ex)
{
    var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");
    logger.LogWarning(ex, "Database initialization failed. Ensure PostgreSQL is running and connection string is correct.");
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
