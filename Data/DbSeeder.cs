using CarServiceAndRepairManagement.Models;
using CarServiceAndRepairManagement.Services;
using Microsoft.EntityFrameworkCore;

namespace CarServiceAndRepairManagement.Data;

public static class DbSeeder
{
    // Demo logins. Change them before any real use.
    public const string StaffEmail = "staff@toyotoautocare.local";
    public const string StaffPassword = "Staff123!";
    public const string CustomerEmail = "customer@toyotoautocare.local";
    public const string CustomerPassword = "Customer123!";

    public static void Seed(AppDbContext db)
    {
        LoyaltyService.SelfCheck();
        Workshop.SelfCheck();

        // shortcut: EnsureCreated builds the tables straight from the models, with no migrations.
        // After changing a model, delete carworkshop.db and restart. Move to migrations once real data must survive.
        db.Database.EnsureCreated();

        // EnsureCreated never alters an existing table, so a database made before stage history existed
        // gets the column added in place (0 = "no history yet", which the tracker understands).
        var columns = db.Database.SqlQueryRaw<string>("SELECT name AS Value FROM pragma_table_info('Appointments')").ToList();
        if (!columns.Contains(nameof(Appointment.StagesReached)))
            db.Database.ExecuteSqlRaw("ALTER TABLE Appointments ADD COLUMN StagesReached INTEGER NOT NULL DEFAULT 0");

        // Each block only runs on an empty table, so restarting never duplicates rows.
        if (!db.CarModels.Any())
        {
            (string Name, string Body)[] lineup =
            [
                ("Vioz", "Compact Sedan"), ("Yariz", "Hatchback"), ("Korolla Altiz", "Sedan"), ("Kamry", "Executive Sedan"),
                ("High-Lux", "Pickup Truck"), ("Fortuno", "7-Seater SUV"), ("Rav-4X", "Compact SUV"), ("Avanzo", "MPV"),
                ("Velozia", "MPV"), ("Innovo Zenyx", "MPV"), ("Alford", "Luxury MPV"), ("K-86X", "Sports Coupe"),
            ];
            db.CarModels.AddRange(lineup.Select(m => new CarModel { Brand = Workshop.Brand, ModelName = m.Name, BodyType = m.Body }));
        }

        if (!db.Parts.Any())
        {
            // Brake fluid and the battery sit just above their threshold, and the R134a canister is already low,
            // so the low-stock alert can be seen on the first job.
            (string Name, string Category, string Sku, int Stock, int Threshold, decimal PriceRm)[] parts =
            [
                ("Fully Synthetic Engine Oil 5W-30 (4L)", "Engine oil", "OIL-5W30-4L", 24, 8, 189m),
                ("Semi-Synthetic Engine Oil 10W-40 (4L)", "Engine oil", "OIL-10W40-4L", 18, 6, 119m),
                ("Diesel Engine Oil 5W-40 (7L)", "Engine oil", "OIL-D5W40-7L", 9, 4, 268m),
                ("Genuine-Spec Oil Filter", "Filters", "FLT-OIL-01", 40, 10, 28m),
                ("Engine Air Filter", "Filters", "FLT-AIR-01", 15, 5, 65m),
                ("Cabin AC Charcoal Filter", "Filters", "FLT-CAB-CH", 12, 5, 58m),
                ("Front Ceramic Brake Pads (Set)", "Brakes", "BRK-PAD-FR", 7, 4, 245m),
                ("Rear Brake Pads (Set)", "Brakes", "BRK-PAD-RR", 6, 4, 185m),
                ("Brake Fluid DOT 4 (500ml)", "Fluids", "FLD-DOT4-500", 6, 5, 32m),
                ("Iridium Spark Plugs (Set of 4)", "Ignition", "IGN-IRD-4", 10, 4, 260m),
                ("Automatic Transmission Fluid (ATF)", "Fluids", "FLD-ATF-4L", 14, 6, 155m),
                ("Long-Life Radiator Coolant (4L)", "Fluids", "FLD-CLT-4L", 11, 5, 78m),
                ("12V Maintenance-Free Car Battery (DIN55 / NS60)", "Electrical", "ELC-BAT-NS60", 4, 3, 330m),
                ("Silicone Wiper Blades (Pair)", "Wipers", "WPR-SIL-PR", 16, 6, 85m),
                ("Serpentine Drive Belt", "Belts", "BLT-SERP-01", 5, 3, 138m),
                ("Fuel Filter Element", "Filters", "FLT-FUEL-01", 8, 4, 95m),
                ("Wheel Alignment and Balancing Weight Kit", "Wheels and tyres", "WHL-BAL-KIT", 20, 6, 45m),
                ("AC Refrigerant R134a Refill Canister", "Air conditioning", "AC-R134A-01", 3, 4, 72m),
            ];
            db.Parts.AddRange(parts.Select(p => new Part
            {
                Name = p.Name, Category = p.Category, Sku = p.Sku, QuantityInStock = p.Stock, LowStockThreshold = p.Threshold, UnitPrice = p.PriceRm,
            }));
        }

        if (!db.ServicePackages.Any())
        {
            db.ServicePackages.AddRange(
                new ServicePackage
                {
                    Name = "Essential Oil and Filter Service", Price = 220m, DurationMinutes = 60,
                    Summary = "Fresh oil and a new filter between periodic services, with a quick check of everything you would notice on the road.",
                    Includes = "Fully synthetic 5W-30, up to 4 litres\nGenuine-spec oil filter\nCoolant, brake and washer fluid topped up\nTyre pressures set to the door-pillar figure\nLights, horn and wipers checked",
                },
                new ServicePackage
                {
                    Name = "10,000km Standard Periodic Maintenance", Price = 380m, DurationMinutes = 120,
                    Summary = "The routine visit every 10,000 km or six months, whichever comes first. Oil, filters and a look underneath.",
                    Includes = "Engine oil and oil filter replaced\nEngine air filter cleaned or replaced\nBrake pads and discs measured\nSuspension and steering joints inspected\nBattery health test\nTyre rotation",
                },
                new ServicePackage
                {
                    Name = "40,000km Major Comprehensive Service", Price = 790m, DurationMinutes = 240,
                    Summary = "Everything in the periodic service, plus the fluids and plugs that wear out by 40,000 km, finished with a road test.",
                    Includes = "Everything in the 10,000km service\nIridium spark plugs replaced\nTransmission fluid drained and refilled\nCoolant flushed and refilled\nBrake fluid replaced\nRoad test with a written report",
                },
                new ServicePackage
                {
                    Name = "Brake System and Fluid Overhaul", Price = 320m, DurationMinutes = 150,
                    Summary = "For a soft pedal, a squeal or a brake warning light. New front pads, clean callipers and fresh fluid.",
                    Includes = "Front ceramic brake pads fitted\nCalliper slide pins cleaned and greased\nDOT 4 brake fluid flushed and bled\nDisc thickness measured and recorded\nRoad test",
                },
                new ServicePackage
                {
                    Name = "Air Conditioning Refresh and Cabin Service", Price = 190m, DurationMinutes = 90,
                    Summary = "Cold air from the vents again, and no musty smell when you switch it on.",
                    Includes = "R134a refrigerant topped up to spec\nNew charcoal cabin filter\nEvaporator cleaning treatment\nVent temperature measured before and after\nLeak check at the service ports",
                });
        }

        if (!db.Staff.Any())
        {
            db.Staff.Add(new Staff
            {
                FullName = "Aiman Rashid", Email = StaffEmail, PhoneNumber = "011-2233 4455", PasswordHash = Passwords.Hash(StaffPassword),
            });
        }

        db.SaveChanges();

        if (!db.Customers.Any())
        {
            var customer = new Customer
            {
                FullName = "Daniel Tan", Email = CustomerEmail, PhoneNumber = "012-345 6789",
                PasswordHash = Passwords.Hash(CustomerPassword), LoyaltyPoints = 250,
            };
            customer.Vehicles.Add(new Vehicle
            {
                CarModel = db.CarModels.First(m => m.ModelName == "High-Lux"), PlateNumber = "VKE 4821", Year = 2021, Color = "Silver",
            });
            customer.LoyaltyTransactions.Add(new LoyaltyTransaction { Type = LoyaltyType.Earned, Points = 250, Description = "Welcome bonus" });
            db.Customers.Add(customer);
            db.SaveChanges();
        }
    }
}
