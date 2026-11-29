using CarServiceAndRepairManagement.Data;
using CarServiceAndRepairManagement.Models;
using CarServiceAndRepairManagement.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarServiceAndRepairManagement.Controllers;

// Module 1: Customer Management (accounts). Vehicles are in GarageController.
public class AccountController(AppDbContext db, IWebHostEnvironment env) : Controller
{
    [HttpGet]
    public IActionResult Register() => View();

    [HttpPost]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        var email = Normalise(model.Email);
        if (ModelState.IsValid && await db.Customers.AnyAsync(c => c.Email == email))
            ModelState.AddModelError(nameof(model.Email), "An account with this email already exists. Log in instead.");
        if (!ModelState.IsValid) return View(model);

        var customer = new Customer
        {
            FullName = model.FullName.Trim(), Email = email, PhoneNumber = model.PhoneNumber.Trim(), PasswordHash = Passwords.Hash(model.Password),
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync();

        await HttpContext.SignInUserAsync(customer.CustomerId, customer.FullName, "Customer");
        TempData["Success"] = "Account created. Add your car to the garage, then book your first visit.";
        return RedirectToAction("Vehicle", "Garage");
    }

    [HttpGet]
    public IActionResult Login() => View();

    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl)
    {
        if (!ModelState.IsValid) return View(model);

        var email = Normalise(model.Email);
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Email == email);
        if (customer == null || !Passwords.Verify(customer.PasswordHash, model.Password))
        {
            ModelState.AddModelError("", "Incorrect email or password.");
            return View(model);
        }

        await HttpContext.SignInUserAsync(customer.CustomerId, customer.FullName, "Customer");
        return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : RedirectToAction("Index", "Appointments");
    }

    // Used by customers and staff.
    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet, Authorize(Roles = "Customer")]
    public async Task<IActionResult> Profile()
    {
        var customer = await Me();
        return await ProfileView(new ProfileViewModel
        {
            FullName = customer.FullName, Email = customer.Email, PhoneNumber = customer.PhoneNumber, ProfileImagePath = customer.ProfileImagePath,
        });
    }

    [HttpPost, Authorize(Roles = "Customer")]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        var customer = await Me();
        model.ProfileImagePath = customer.ProfileImagePath;
        ProfilePictures.Validate(model.Picture, ModelState);
        var email = Normalise(model.Email);
        if (ModelState.IsValid && await db.Customers.AnyAsync(c => c.Email == email && c.CustomerId != customer.CustomerId))
            ModelState.AddModelError(nameof(model.Email), "Another account already uses this email.");
        if (!ModelState.IsValid) return await ProfileView(model);

        var oldPicture = customer.ProfileImagePath;
        if (model.Picture != null) customer.ProfileImagePath = await ProfilePictures.SaveAsync(model.Picture, env.WebRootPath);
        customer.FullName = model.FullName.Trim();
        customer.Email = email;
        customer.PhoneNumber = model.PhoneNumber.Trim();
        await db.SaveChangesAsync();
        // The old picture goes only after the new path is saved, so a failed save never leaves a broken link.
        if (customer.ProfileImagePath != oldPicture) ProfilePictures.Delete(oldPicture, env.WebRootPath);

        await HttpContext.SignInUserAsync(customer.CustomerId, customer.FullName, "Customer");
        TempData["Success"] = "Profile saved.";
        return RedirectToAction(nameof(Profile));
    }

    // Removes the customer with their garage, appointments, receipts and points history (cascade delete).
    [HttpPost, Authorize(Roles = "Customer")]
    public async Task<IActionResult> Delete()
    {
        var customer = await Me();
        var carInWorkshop = await db.Appointments.AnyAsync(a => a.CustomerId == customer.CustomerId
            && a.Status != AppointmentStatus.Booked && a.Status != AppointmentStatus.Completed && a.Status != AppointmentStatus.Cancelled);
        if (carInWorkshop)
        {
            TempData["Error"] = "One of your cars is in the workshop right now. You can delete your account once it has been collected.";
            return RedirectToAction(nameof(Profile));
        }

        db.Customers.Remove(customer);
        await db.SaveChangesAsync();
        ProfilePictures.Delete(customer.ProfileImagePath, env.WebRootPath);

        await HttpContext.SignOutAsync();
        TempData["Success"] = "Your account and everything in it has been deleted.";
        return RedirectToAction("Index", "Home");
    }

    private async Task<Customer> Me() => (await db.Customers.FindAsync(User.Id()))!;

    private async Task<IActionResult> ProfileView(ProfileViewModel model)
    {
        var id = User.Id();
        ViewBag.Points = (await db.Customers.FindAsync(id))!.LoyaltyPoints;
        ViewBag.Loyalty = await db.LoyaltyTransactions.Where(t => t.CustomerId == id).OrderByDescending(t => t.CreatedAt).ToListAsync();
        return View("Profile", model);
    }

    private static string Normalise(string email) => email.Trim().ToLowerInvariant();
}
