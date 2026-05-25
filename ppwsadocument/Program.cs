using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using ppwsadocument.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    if (connectionString != null && connectionString.Contains("Data Source=ppwsadocument.db"))
    {
        // Force absolute path for IIS deployment
        var dbPath = Path.Combine(builder.Environment.ContentRootPath, "ppwsadocument.db");
        options.UseSqlite($"Data Source={dbPath}");
    }
    else
    {
        options.UseSqlite(connectionString);
    }
});

builder.Services.AddDbContext<ExternalDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("ItcdbConnection")));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    db.Database.Migrate(); // Changed from EnsureCreated() to Migrate() to apply pending schema changes
}

// Configure the HTTP request pipeline.
// Temporarily enable Developer Exception Page in all environments (including Production) to debug the error.
app.UseDeveloperExceptionPage();

if (!app.Environment.IsDevelopment())
{
    // Temporarily disabled the generic error page
    // app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
