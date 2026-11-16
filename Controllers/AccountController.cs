using System.Security.Claims;
using ElectronicRepairSystem.Data;
using ElectronicRepairSystem.Models;
using ElectronicRepairSystem.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ElectronicRepairSystem.Controllers;

public class AccountController(AppDbContext db, IWebHostEnvironment env) : Controller
{
    private const long MaxPictureBytes = 2 * 1024 * 1024;
    private static readonly string[] PictureExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private static readonly PasswordHasher<object> Hasher = new();

    [HttpGet]
    public IActionResult Register() => View();

    [HttpPost]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (ModelState.IsValid && await EmailTaken(model.Email))
            ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
        if (!ModelState.IsValid) return View(model);

        var customer = new Customer
        {
            FullName = model.FullName.Trim(),
            Email = Normalise(model.Email),
            PhoneNumber = model.PhoneNumber.Trim(),
            PasswordHash = Hasher.HashPassword(null!, model.Password),
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync();

        await SignIn(customer.CustomerId, customer.FullName, "Customer");
        TempData["Success"] = "Your account has been created. You can book a repair now.";
        return RedirectToAction("Create", "Booking");
    }

    [HttpGet]
    public IActionResult Login() => View();

    // One login form for both roles: customers are checked first, then staff.
    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl)
    {
        if (!ModelState.IsValid) return View(model);

        var email = Normalise(model.Email);
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Email == email);
        var staff = customer == null ? await db.Staff.FirstOrDefaultAsync(s => s.Email == email) : null;
        var hash = customer?.PasswordHash ?? staff?.PasswordHash;

        if (hash == null || Hasher.VerifyHashedPassword(null!, hash, model.Password) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("", "Incorrect email or password.");
            return View(model);
        }

        if (customer != null) await SignIn(customer.CustomerId, customer.FullName, "Customer");
        else await SignIn(staff!.StaffId, staff.FullName, "Staff");

        if (Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return staff != null ? RedirectToAction("Dashboard", "Staff") : RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet, Authorize(Roles = "Customer")]
    public async Task<IActionResult> Profile()
    {
        var customer = (await db.Customers.FindAsync(User.Id()))!;
        return View(new ProfileViewModel
        {
            FullName = customer.FullName,
            Email = customer.Email,
            PhoneNumber = customer.PhoneNumber,
            ProfileImagePath = customer.ProfileImagePath,
        });
    }

    [HttpPost, Authorize(Roles = "Customer")]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        var customer = (await db.Customers.FindAsync(User.Id()))!;
        model.ProfileImagePath = customer.ProfileImagePath;

        var extension = Path.GetExtension(model.Picture?.FileName ?? "").ToLowerInvariant();
        if (model.Picture != null && !PictureExtensions.Contains(extension))
            ModelState.AddModelError(nameof(model.Picture), "Please upload a JPG, PNG or WebP image.");
        else if (model.Picture?.Length > MaxPictureBytes)
            ModelState.AddModelError(nameof(model.Picture), "The picture must be 2 MB or smaller.");
        if (ModelState.IsValid && await EmailTaken(model.Email, customer.CustomerId))
            ModelState.AddModelError(nameof(model.Email), "Another account already uses this email.");
        if (!ModelState.IsValid) return View(model);

        if (model.Picture != null)
        {
            // Saved under a random name so one user's upload can never overwrite another's.
            var folder = Path.Combine(env.WebRootPath, "uploads");
            Directory.CreateDirectory(folder);
            var fileName = $"{Guid.NewGuid():N}{extension}";
            await using (var stream = System.IO.File.Create(Path.Combine(folder, fileName)))
            {
                await model.Picture.CopyToAsync(stream);
            }
            DeletePicture(customer.ProfileImagePath);
            customer.ProfileImagePath = $"/uploads/{fileName}";
        }

        customer.FullName = model.FullName.Trim();
        customer.Email = Normalise(model.Email);
        customer.PhoneNumber = model.PhoneNumber.Trim();
        await db.SaveChangesAsync();

        await SignIn(customer.CustomerId, customer.FullName, "Customer"); // refresh the name shown in the navbar
        TempData["Success"] = "Your profile has been updated.";
        return RedirectToAction(nameof(Profile));
    }

    // Deleting the customer also removes their appointments, invoices and repair logs (cascade delete).
    [HttpPost, Authorize(Roles = "Customer")]
    public async Task<IActionResult> Delete()
    {
        var customer = (await db.Customers.FindAsync(User.Id()))!;
        db.Customers.Remove(customer);
        await db.SaveChangesAsync();
        DeletePicture(customer.ProfileImagePath);

        await HttpContext.SignOutAsync();
        TempData["Success"] = "Your account has been deleted.";
        return RedirectToAction("Index", "Home");
    }

    private static string Normalise(string email) => email.Trim().ToLowerInvariant();

    // Emails must be unique across customers and staff, because both log in through the same form.
    private async Task<bool> EmailTaken(string email, int? exceptCustomerId = null)
    {
        email = Normalise(email);
        return await db.Customers.AnyAsync(c => c.Email == email && c.CustomerId != exceptCustomerId)
            || await db.Staff.AnyAsync(s => s.Email == email);
    }

    private void DeletePicture(string? path)
    {
        if (path != null) System.IO.File.Delete(Path.Combine(env.WebRootPath, path.TrimStart('/')));
    }

    private Task SignIn(int id, string name, string role) =>
        HttpContext.SignInAsync(new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, id.ToString()),
            new Claim(ClaimTypes.Name, name),
            new Claim(ClaimTypes.Role, role),
        ], CookieAuthenticationDefaults.AuthenticationScheme)));
}
