using HDT_v2.Security;
using HDT_v2.Services;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/Denied";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

builder.Services.AddAuthorization(options =>
{
    foreach (var permission in new[] { "reports", "accounts", "backups", "logs", "catalog", "readers", "circulation", "stock" })
    {
        options.AddPolicy($"LibraryPermission:{permission}", policy =>
            policy.RequireAuthenticatedUser().AddRequirements(new LibraryPermissionRequirement(permission)));
    }
});

builder.Services.AddSingleton<LibraryStore>();
builder.Services.AddSingleton<LibraryPermissionHandler>();
builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationHandler>(services =>
    services.GetRequiredService<LibraryPermissionHandler>());
builder.Services.AddHostedService<DailyBackupService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
