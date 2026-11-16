using ElectronicRepairSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace ElectronicRepairSystem.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Staff> Staff => Set<Staff>();
    public DbSet<DeviceModel> DeviceModels => Set<DeviceModel>();
    public DbSet<SparePart> SpareParts => Set<SparePart>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<AppointmentPart> AppointmentParts => Set<AppointmentPart>();
    public DbSet<RepairLog> RepairLogs => Set<RepairLog>();
    public DbSet<Invoice> Invoices => Set<Invoice>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // Store enums as text so the tables are readable in SQLite Viewer.
        builder.Properties<AppointmentStatus>().HaveConversion<string>();
        builder.Properties<PaymentMethod>().HaveConversion<string>();
        builder.Properties<PaymentStatus>().HaveConversion<string>();
    }
}
