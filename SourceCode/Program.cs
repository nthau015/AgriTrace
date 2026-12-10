using AgriTraceSystem.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

string contentRoot = Directory.GetCurrentDirectory();
if (!Directory.Exists(Path.Combine(contentRoot, "wwwroot")))
{
    var candidate = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", ".."));
    if (Directory.Exists(Path.Combine(candidate, "wwwroot")))
        contentRoot = candidate;
}

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = contentRoot
});

var keysDir = new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "App_Data", "Keys"));
keysDir.Create();
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(keysDir)
    .SetApplicationName("AgriTracePlatform");

var connStr = builder.Configuration.GetConnectionString("DefaultConnection")
              ?? "Server=(localdb)\\MSSQLLocalDB;Database=AgriTracePlatformDb;Trusted_Connection=True;TrustServerCertificate=True";
var allowFallback = builder.Configuration.GetValue("DatabaseSettings:EnableAutoInMemoryFallback", true);

bool sqlServerAvailable = false;

try
{
    using var probeConn = new SqlConnection(connStr);
    await probeConn.OpenAsync();
    sqlServerAvailable = true;
}
catch (SqlException ex)
{
    Console.WriteLine($"SQL Server connection failed: {ex.Message}");
}
string activeDbMode;
if (sqlServerAvailable || !allowFallback)
{
    activeDbMode = "SQL Server";
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlServer(connStr));
}
else
{
    activeDbMode = "In-Memory";
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseInMemoryDatabase("AgriTracePlatformDb"));
}

builder.Services.AddSingleton(new DatabaseRuntimeInfo(activeDbMode, sqlServerAvailable));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.Name = "AgriTrace.Session";
        options.ExpireTimeSpan = TimeSpan.FromHours(12);
    });

builder.Services.AddAuthorization();
builder.Services.AddControllersWithViews();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.EnsureCreatedAsync();
    await DbInitializer.SeedAsync(db);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

public record DatabaseRuntimeInfo(string ModeDescription, bool IsSqlServerConnected);