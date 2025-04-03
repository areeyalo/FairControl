using FairControlManagement.Interfaces;
using FairControlManagement.Models;
using FairControlManagement.Repositories;
using FairControlManagement.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddControllersWithViews();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30); 
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
builder.Services.AddHttpContextAccessor(); 
builder.Services.AddHttpClient();

builder.Services.AddDbContext<fairdatabaseContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));


builder.Services.AddDbContext<fairmonitoringContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("SecondConnection")));

builder.Services.AddScoped<IUploadRepository, UploadRepository>();
builder.Services.AddScoped<AuthenServices, AuthenServices>();
builder.Services.AddScoped<RoleEntitiesServices, RoleEntitiesServices>();
builder.Services.AddScoped<LogServices, LogServices>();
var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}   

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UsePathBase("/FCM"); 
app.UseRouting();
app.UseAuthorization();
app.UseAuthorization();
app.UseSession();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Login}/{action=Login}");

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
