using FairControlManagement.Interfaces;
using FairControlManagement.Models;
using FairControlManagement.Repositories;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllersWithViews();

// เชื่อมต่อฐานข้อมูลผ่าน DbContext
builder.Services.AddDbContext<fairdatabaseContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IUploadRepository, UploadRepository>();

var app = builder.Build();

// Configure the HTTP request pipeline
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
    pattern: "{controller=Index}/{action=Import}");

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
