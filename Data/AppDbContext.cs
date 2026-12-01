using CarServiceAndRepairManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace CarServiceAndRepairManagement.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Staff> Staff => Set<Staff>();
    public DbSet<CarModel> CarModels => Set<CarModel>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<ServicePackage> ServicePackages => Set<ServicePackage>();
    public DbSet<Part> Parts => Set<Part>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<AppointmentPart> AppointmentParts => Set<AppointmentPart>();
    public DbSet<AppointmentLog> AppointmentLogs => Set<AppointmentLog>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<LoyaltyTransaction> LoyaltyTransactions => Set<LoyaltyTransaction>();

    // Emails are unique across customers AND staff, so the one login page can never match two accounts.
    // Pass the id of the account being edited so its own email does not count.
    public async Task<bool> EmailInUse(string email, int? exceptCustomerId = null, int? exceptStaffId = null) =>
        await Customers.AnyAsync(c => c.Email == email && c.CustomerId != exceptCustomerId)
        || await Staff.AnyAsync(s => s.Email == email && s.StaffId != exceptStaffId);

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // Enums are stored as text so the tables read clearly in SQLite Viewer.
        builder.Properties<AppointmentType>().HaveConversion<string>();
        builder.Properties<AppointmentStatus>().HaveConversion<string>();
        builder.Properties<PaymentMethod>().HaveConversion<string>();
        builder.Properties<PaymentStatus>().HaveConversion<string>();
        builder.Properties<PaymentPurpose>().HaveConversion<string>();
        builder.Properties<LoyaltyType>().HaveConversion<string>();
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        // Catalogue rows that customer records point at cannot be deleted while in use
        // (the default would cascade and wipe vehicles, appointments and receipts).
        model.Entity<Vehicle>().HasOne(v => v.CarModel).WithMany(m => m.Vehicles).OnDelete(DeleteBehavior.Restrict);
        model.Entity<AppointmentPart>().HasOne(p => p.Part).WithMany().OnDelete(DeleteBehavior.Restrict);
        model.Entity<Appointment>().HasOne(a => a.ServicePackage).WithMany().OnDelete(DeleteBehavior.Restrict);

        // Deleting a staff account keeps their log entries; the name is stored on each entry.
        model.Entity<AppointmentLog>().HasOne(l => l.Staff).WithMany().OnDelete(DeleteBehavior.SetNull);
    }
}
