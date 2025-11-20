using System.Globalization;
using faircontrolmanagement.Data;
using FairControlManagement.Data;
using FairControlManagement.Interfaces;
using FairControlManagement.Models;
using FairControlManagement.Repositories;
using FairControlManagement.Services;
using Microsoft.EntityFrameworkCore;
using NuGet.Configuration;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews()
    .AddSessionStateTempDataProvider();

builder.Services.AddSession(options => //session timeout
{
    options.IdleTimeout = TimeSpan.FromMinutes(30); 
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
builder.Services.AddHttpContextAccessor(); 
builder.Services.AddHttpClient();

builder.Services.AddDbContext<fairdatabaseContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddDbContext<fairexpensedatabaseContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("SecondConnection")));
builder.Services.AddDbContext<WacoalMonitoringDatabaseContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("WacoalMonitoringConnection")));

//Web API
var environment = builder.Configuration["Environment"];
builder.Services.Configure<WebAPISetting>(
    builder.Configuration.GetSection($"WebAPIConnection:{environment}"));

//FTP Connection
builder.Services.Configure<FTPSetting>(
    builder.Configuration.GetSection($"FTPConnection:{environment}")
);

// For FTP billing connection settings
builder.Services.Configure<FTPBillSetting>(
    builder.Configuration.GetSection($"FTPBillConnection:{environment}")
);


builder.Services.AddScoped<AuthenServices, AuthenServices>();
builder.Services.AddScoped<RoleEntitiesServices, RoleEntitiesServices>();
builder.Services.AddScoped<LogServices, LogServices>();
builder.Services.AddScoped<IDocumentService, DocumentService>();
builder.Services.AddScoped<IDocumentRepository, DocumentRepository>();
builder.Services.AddScoped<IReuploadRepository, ReuploadRepository>();
builder.Services.AddScoped<IReuploadService, ReuploadService>();
builder.Services.AddScoped<IFtpService, FtpService>();

builder.Services.AddScoped<LoadDataServices, LoadDataServices>();
builder.Services.AddScoped<IMasterDataServices, MasterDataServices>();


var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
var cultureInfo = new CultureInfo("en-US");
CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;
app.UsePathBase("/FCM");
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();
app.UseAuthorization();
app.UseSession();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Login}/{action=Index}");

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    try
    {
        var context = services.GetRequiredService<fairdatabaseContext>();
        context.Database.Migrate();
        logger.LogInformation("Database connection successful.");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "An error occurred while connecting to the database.");
    }
}

app.Run();
