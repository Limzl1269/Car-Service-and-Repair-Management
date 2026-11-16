using System.Diagnostics;
using ElectronicRepairSystem.Models;
using Microsoft.AspNetCore.Identity;

namespace ElectronicRepairSystem.Data;

public static class DbSeeder
{
    // Demo staff login for the dashboard. Change it before any real use.
    // The staff ID is deliberately not an email address: staff are the one exception to the email rule.
    public const string StaffEmail = "StaffAccess";
    public const string StaffPassword = "Staff1234";

    public static void Seed(AppDbContext db)
    {
        // Self-check for the invoice maths: RM150.00 of parts + 8% tax = RM162.00.
        Debug.Assert(Invoice.Totals([100m, 50m]) == (150m, 12m, 162m));

        // shortcut: EnsureCreated builds the tables straight from the models, with no migrations.
        // After changing a model, delete repair.db and restart. Move to migrations once real data must survive.
        db.Database.EnsureCreated();

        // Re-applied on every start, so the staff login always matches the constants above,
        // even when repair.db already exists. Stored in lower case because the login form lower-cases what is typed.
        var staff = db.Staff.FirstOrDefault();
        if (staff == null) db.Staff.Add(staff = new Staff { FullName = "Workshop Staff" });
        staff.Email = StaffEmail.ToLowerInvariant();
        staff.PasswordHash = new PasswordHasher<object>().HashPassword(null!, StaffPassword);
        db.SaveChanges();

        if (db.DeviceModels.Any()) return; // the catalogue below is only seeded once

        // Stock levels are mixed on purpose: 0 shows the greyed-out card, 1 to 3 trigger low-stock alerts.
        (string Brand, string Model, (string Name, decimal Price, int Stock)[] Parts)[] catalogue =
        [
            ("Apple", "iPhone 15", [("Screen", 899m, 8), ("Battery", 329m, 2), ("Charging Port", 249m, 0), ("Rear Camera", 459m, 5)]),
            ("Apple", "iPhone 13", [("Screen", 599m, 6), ("Battery", 259m, 4), ("Charging Port", 199m, 7), ("Speaker", 149m, 0)]),
            ("Apple", "MacBook Air M2", [("Display Assembly", 1899m, 2), ("Battery", 699m, 5), ("Keyboard", 549m, 4), ("Trackpad", 399m, 0)]),
            ("Samsung", "Galaxy S24", [("Screen", 799m, 5), ("Battery", 289m, 9), ("Charging Port", 229m, 1), ("Back Glass", 179m, 6)]),
            ("Samsung", "Galaxy A55", [("Screen", 399m, 10), ("Battery", 189m, 3), ("Charging Port", 149m, 8)]),
            ("Xiaomi", "14", [("Screen", 549m, 4), ("Battery", 219m, 0), ("Rear Camera", 329m, 6)]),
        ];

        foreach (var (brand, model, parts) in catalogue)
        {
            db.DeviceModels.Add(new DeviceModel
            {
                Brand = brand,
                ModelName = model,
                SpareParts = parts.Select(p => new SparePart { PartName = p.Name, UnitPrice = p.Price, StockQuantity = p.Stock }).ToList(),
            });
        }

        db.SaveChanges();
    }
}
