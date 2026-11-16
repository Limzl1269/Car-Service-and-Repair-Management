using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ElectronicRepairSystem.Models;

[Index(nameof(Email), IsUnique = true)]
public class Customer
{
    public int CustomerId { get; set; }
    [StringLength(100)] public string FullName { get; set; } = "";
    [StringLength(150)] public string Email { get; set; } = "";
    [StringLength(20)] public string PhoneNumber { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string? ProfileImagePath { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public List<Appointment> Appointments { get; set; } = [];
}
