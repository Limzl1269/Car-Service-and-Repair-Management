using System.ComponentModel.DataAnnotations;

namespace ElectronicRepairSystem.Models;

// Name, email and phone: shared by registration, profile editing and checkout.
public class ContactViewModel
{
    [Required, Display(Name = "Full name")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Full name must be between 2 and 100 characters.")]
    public string FullName { get; set; } = "";

    [Required, EmailAddress(ErrorMessage = "Enter a valid email address."), StringLength(150)]
    public string Email { get; set; } = "";

    [Required, Display(Name = "Phone number")]
    [RegularExpression(@"^\+?[0-9][0-9\s-]{7,14}$", ErrorMessage = "Enter a valid phone number, e.g. 012-345 6789.")]
    public string PhoneNumber { get; set; } = "";
}

public class RegisterViewModel : ContactViewModel
{
    [Required, DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
    public string Password { get; set; } = "";

    [Required, DataType(DataType.Password), Display(Name = "Confirm password")]
    [Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
    public string ConfirmPassword { get; set; } = "";
}

public class LoginViewModel
{
    // No email-format check at login: the staff ID is not an email address.
    // Customers still need a real email to register or edit their profile.
    [Required]
    public string Email { get; set; } = "";

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = "";
}

public class ProfileViewModel : ContactViewModel
{
    [Display(Name = "Profile picture")]
    public IFormFile? Picture { get; set; }

    // Display only: the picture currently saved for this account.
    public string? ProfileImagePath { get; set; }
}
 