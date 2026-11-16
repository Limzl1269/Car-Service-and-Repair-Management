using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ElectronicRepairSystem.Models;

[Index(nameof(Email), IsUnique = true)]
public class Staff
{
    public int StaffId { get; set; }
    [StringLength(100)] public string FullName { get; set; } = "";
    [StringLength(150)] public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
}
