// Identity services
using ByteBoard.Data;
using ByteBoard.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add database context
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

// Add Identity services with Roles support
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false; // Allow login without email confirmation for dev
})
    .AddRoles<IdentityRole>() // Add this line to enable roles!
    .AddEntityFrameworkStores<ApplicationDbContext>();

// Add MVC and Razor Pages services
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages(); // Required for Identity UI

// Configure routing: lowercase URLs with trailing slashes
builder.Services.AddRouting(options =>
{
    options.LowercaseUrls = true;
    options.AppendTrailingSlash = true;
});

var app = builder.Build();

// Seed the database
using (var scope = app.Services.CreateScope())
{
    await SeedData.InitializeAsync(scope.ServiceProvider);
}

// Middleware pipeline
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

// Configure routes
// IMPORTANT: Area route must come BEFORE other routes
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}"
);

// Boards-specific routes (for Tag Helper URL generation)
app.MapControllerRoute(
    name: "boards",
    pattern: "boards/{action=Index}/{id?}",
    defaults: new { controller = "Boards" }
);

//app.MapControllerRoute(
//    name: "PagingAndSorting",
//    pattern: "Threads/page/{num?}/sortby/{sortBy?}",
//    defaults: new { controller = "Boards", action = "Index" }
//);

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Landing}/{action=Index}/{id?}"
);

app.MapRazorPages(); // Required for Identity UI

app.Run();