using CarServiceAndRepairManagement.Data;
using CarServiceAndRepairManagement.Models;
using CarServiceAndRepairManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarServiceAndRepairManagement.Controllers;

// Module 2: Staff Management. Separate staff sign-in, the dashboard, own profile, and the team list.
[Authorize(Roles = "Staff")]
public class StaffController(AppDbContext db, IWebHostEnvironment env) : Controller
{
    [HttpGet, AllowAnonymous]
    public IActionResult Login() => View();

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl)
    {
        if (!ModelState.IsValid) return View(model);

        var email = Normalise(model.Email);
        var staff = await db.Staff.FirstOrDefaultAsync(s => s.Email == email);
        if (staff == null || !Passwords.Verify(staff.PasswordHash, model.Password))
        {
            ModelState.AddModelError("", "Incorrect email or password.");
            return View(model);
        }

        await HttpContext.SignInUserAsync(staff.StaffId, staff.FullName, "Staff");
        return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : RedirectToAction(nameof(Dashboard));
    }

    public async Task<IActionResult> Dashboard()
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);
        var appointments = await db.Appointments
            .Include(a => a.Customer)
            .Include(a => a.Vehicle).ThenInclude(v => v.CarModel)
            .Include(a => a.ServicePackage)
            .Where(a => a.Status != AppointmentStatus.Cancelled
                && (a.Status != AppointmentStatus.Completed || (a.ScheduledAt >= today && a.ScheduledAt < tomorrow)))
            .OrderBy(a => a.ScheduledAt)
            .ToListAsync();

        return View(new StaffDashboardViewModel(
            appointments.Where(a => a.ScheduledAt >= today && a.ScheduledAt < tomorrow).ToList(),
            appointments.Where(a => a.Status != AppointmentStatus.Completed).ToList(),
            await db.Parts.Where(p => p.QuantityInStock <= p.LowStockThreshold).OrderBy(p => p.QuantityInStock).ToListAsync(),
            await db.AppointmentLogs.Include(l => l.Appointment).OrderByDescending(l => l.CreatedAt).Take(12).ToListAsync(),
            await db.Payments.CountAsync(p => p.Status == PaymentStatus.Pending)));
    }

    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var staff = await Me();
        return View(new ProfileViewModel
        {
            FullName = staff.FullName, Email = staff.Email, PhoneNumber = staff.PhoneNumber, ProfileImagePath = staff.ProfileImagePath,
        });
    }

    [HttpPost]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        var staff = await Me();
        model.ProfileImagePath = staff.ProfileImagePath;
        ProfilePictures.Validate(model.Picture, ModelState);
        var email = Normalise(model.Email);
        if (ModelState.IsValid && await db.Staff.AnyAsync(s => s.Email == email && s.StaffId != staff.StaffId))
            ModelState.AddModelError(nameof(model.Email), "Another staff account already uses this email.");
        if (!ModelState.IsValid) return View(model);

        var oldPicture = staff.ProfileImagePath;
        if (model.Picture != null) staff.ProfileImagePath = await ProfilePictures.SaveAsync(model.Picture, env.WebRootPath);
        staff.FullName = model.FullName.Trim();
        staff.Email = email;
        staff.PhoneNumber = model.PhoneNumber.Trim();
        await db.SaveChangesAsync();
        // The old picture goes only after the new path is saved, so a failed save never leaves a broken link.
        if (staff.ProfileImagePath != oldPicture) ProfilePictures.Delete(oldPicture, env.WebRootPath);

        await HttpContext.SignInUserAsync(staff.StaffId, staff.FullName, "Staff");
        TempData["Success"] = "Profile saved.";
        return RedirectToAction(nameof(Profile));
    }

    public async Task<IActionResult> Team()
    {
        ViewBag.MyId = User.Id();
        return View(await db.Staff.OrderBy(s => s.FullName).ToListAsync());
    }

    [HttpGet]
    public IActionResult NewStaff() => View();

    [HttpPost]
    public async Task<IActionResult> NewStaff(RegisterViewModel model)
    {
        var email = Normalise(model.Email);
        if (ModelState.IsValid && await db.Staff.AnyAsync(s => s.Email == email))
            ModelState.AddModelError(nameof(model.Email), "A staff account with this email already exists.");
        if (!ModelState.IsValid) return View(model);

        var staff = new Staff
        {
            FullName = model.FullName.Trim(), Email = email, PhoneNumber = model.PhoneNumber.Trim(), PasswordHash = Passwords.Hash(model.Password),
        };
        db.Staff.Add(staff);
        await db.SaveChangesAsync();

        TempData["Success"] = $"{staff.FullName} can now sign in to the staff portal.";
        return RedirectToAction(nameof(Team));
    }

    // Staff may remove other staff accounts, never their own (the Team page hides the button too).
    // Their entries in the appointment logs stay, with the name kept on each entry.
    [HttpPost]
    public async Task<IActionResult> DeleteStaff(int id)
    {
        if (id == User.Id())
        {
            TempData["Error"] = "You cannot delete your own account. Ask another member of staff to do it.";
            return RedirectToAction(nameof(Team));
        }
        if (await db.Staff.FindAsync(id) is not { } staff) return NotFound();

        db.Staff.Remove(staff);
        await db.SaveChangesAsync();
        ProfilePictures.Delete(staff.ProfileImagePath, env.WebRootPath);

        TempData["Success"] = $"{staff.FullName}'s account was deleted. Their log entries are kept.";
        return RedirectToAction(nameof(Team));
    }

    private async Task<Staff> Me() => (await db.Staff.FindAsync(User.Id()))!;

    private static string Normalise(string email) => email.Trim().ToLowerInvariant();
}
