using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using kiemtragk.Models;

var builder = WebApplication.CreateBuilder(args);

// 1. CẤU HÌNH KẾT NỐI DATABASE
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// 2. CẤU HÌNH IDENTITY
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequiredLength = 4;
})
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

// --- Câu 9: CẤU HÌNH GOOGLE AUTHENTICATION ---
builder.Services.AddAuthentication()
    .AddGoogle(options =>
    {
        options.ClientId = "YOUR_GOOGLE_CLIENT_ID";
        options.ClientSecret = "YOUR_GOOGLE_CLIENT_SECRET";
    });

// --- Cấu hình Cookie chuyển hướng ---
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.LogoutPath = "/Identity/Account/Logout";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
});

// 3. CÁC DỊCH VỤ MVC
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminFolder", policy => policy.RequireRole("Admin"));
    options.AddPolicy("StudentFolder", policy => policy.RequireRole("Student"));
});

var app = builder.Build();

// 4. HTTP REQUEST PIPELINE
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages();

// --- ROUTE & PHÂN QUYỀN ---
app.MapControllerRoute(
    name: "courses_public",
    pattern: "courses",
    defaults: new { controller = "Home", action = "Index" })
    .AllowAnonymous();

app.MapControllerRoute(
    name: "home_alias",
    pattern: "home",
    defaults: new { controller = "Home", action = "Index" });

app.MapControllerRoute(
    name: "admin_route",
    pattern: "Admin/{controller=Course}/{action=Index}/{id?}")
    .RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

app.MapControllerRoute(
    name: "enroll_route",
    pattern: "Enroll/{action=Index}/{id?}",
    defaults: new { controller = "Enrollment" })
    .RequireAuthorization(new AuthorizeAttribute { Roles = "Student" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// --- SEED DATA & INTERCEPTOR ---
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var context = services.GetRequiredService<ApplicationDbContext>();
    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

    // Interceptor chặn lỗi Null FullName
    context.SavingChanges += (sender, args) =>
    {
        var newUsers = context.ChangeTracker.Entries<ApplicationUser>()
            .Where(e => e.State == EntityState.Added);
        foreach (var entry in newUsers)
        {
            if (string.IsNullOrEmpty(entry.Entity.FullName)) entry.Entity.FullName = "Sinh viên mới đăng ký";
        }
    };

    string[] roleNames = { "Admin", "Student" };
    foreach (var roleName in roleNames)
    {
        if (!await roleManager.RoleExistsAsync(roleName)) await roleManager.CreateAsync(new IdentityRole(roleName));
    }

    if (!context.Categories.Any())
    {
        var cntt = new Category { Name = "Công nghệ thông tin" };
        context.Categories.Add(cntt);
        context.SaveChanges();
    }

    var adminEmail = "admin@kiemtra.com";
    if (await userManager.FindByEmailAsync(adminEmail) == null)
    {
        var newAdmin = new ApplicationUser { UserName = adminEmail, Email = adminEmail, FullName = "Hệ thống Quản trị viên", EmailConfirmed = true };
        var result = await userManager.CreateAsync(newAdmin, "admin@123");
        if (result.Succeeded) await userManager.AddToRoleAsync(newAdmin, "Admin");
    }
}

app.Run();