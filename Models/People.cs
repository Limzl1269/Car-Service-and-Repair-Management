using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace CarServiceAndRepairManagement.Models;

[Index(nameof(Email), IsUnique = true)]
public class Customer
{
    public int CustomerId { get; set; }
    [StringLength(100)] public string FullName { get; set; } = "";
    [StringLength(150)] public string Email { get; set; } = "";
    [StringLength(20)] public string PhoneNumber { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string? ProfileImagePath { get; set; }
    public int LoyaltyPoints { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public List<Vehicle> Vehicles { get; set; } = [];
    public List<Appointment> Appointments { get; set; } = [];
    public List<LoyaltyTransaction> LoyaltyTransactions { get; set; } = [];
}

[Index(nameof(Email), IsUnique = true)]
public class Staff
{
    public int StaffId { get; set; }
    [StringLength(100)] public string FullName { get; set; } = "";
    [StringLength(150)] public string Email { get; set; } = "";
    [StringLength(20)] public string PhoneNumber { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string? ProfileImagePath { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
