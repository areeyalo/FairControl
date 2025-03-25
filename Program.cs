using FairControlManagement.Interfaces;
using FairControlManagement.Models;
using FairControlManagement.Repositories;
using FairControlManagement.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddControllersWithViews();

builder.Services.AddHttpClient();

builder.Services.AddDbContext<fairdatabaseContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));


builder.Services.AddDbContext<fairmonitoringContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("SecondConnection")));

builder.Services.AddScoped<IUploadRepository, UploadRepository>();
builder.Services.AddScoped<AuthenServices, AuthenServices>();
var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}   

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseAuthorization();

// กำหนดเส้นทางเริ่มต้น
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Approved}/{action=Approved}");

// ตรวจสอบการเชื่อมต่อและจัดการฐานข้อมูล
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
