using CarServiceAndRepairManagement.Data;
using CarServiceAndRepairManagement.Hubs;
using CarServiceAndRepairManagement.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// QuestPDF is free for students and small projects under its Community licence.
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

// Every POST must carry the anti-forgery token (Razor forms add it automatically).
builder.Services.AddControllersWithViews(options => options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddSignalR();

// One cookie for both roles; the role claim ("Customer" or "Staff") decides what a user can open.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    string[] staffAreas = ["/Staff", "/Workshop", "/Inventory", "/CarModels"];

    // Staff pages send people to the staff sign-in, everything else to the customer one.
    // Script requests (SignalR, fetch) get a plain 401 instead of a redirect.
    Task ToSignIn(RedirectContext<CookieAuthenticationOptions> context)
    {
        if (context.Request.Headers.XRequestedWith == "XMLHttpRequest")
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }
        var isStaffArea = staffAreas.Any(area => context.Request.Path.StartsWithSegments(area));
        var loginPath = isStaffArea ? "/Staff/Login" : "/Account/Login";
        var returnUrl = Uri.EscapeDataString(context.Request.Path + context.Request.QueryString);
        context.Response.Redirect($"{loginPath}?ReturnUrl={returnUrl}");
        return Task.CompletedTask;
    }
    options.Events.OnRedirectToLogin = ToSignIn;
    options.Events.OnRedirectToAccessDenied = ToSignIn;

    // Reject cookies whose account is gone (deleted, or carworkshop.db was reset).
    options.Events.OnValidatePrincipal = async context =>
    {
        var user = context.Principal!;
        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        var id = user.Id();
        var exists = user.IsInRole("Staff")
            ? await db.Staff.AnyAsync(s => s.StaffId == id)
            : await db.Customers.AnyAsync(c => c.CustomerId == id);
        if (!exists)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync();
        }
    };
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    DbSeeder.Seed(scope.ServiceProvider.GetRequiredService<AppDbContext>());
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

// Serves files added while the app runs (profile pictures). MapStaticAssets only knows build-time files.
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapHub<WorkshopHub>("/hubs/workshop");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
