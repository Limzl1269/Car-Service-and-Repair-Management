using Microsoft.AspNetCore.Identity;

namespace CarServiceAndRepairManagement.Services;

// ASP.NET Core's PasswordHasher: salted PBKDF2, so the database never holds a readable password.
public static class Passwords
{
    private static readonly PasswordHasher<object> Hasher = new();

    public static string Hash(string password) => Hasher.HashPassword(null!, password);

    public static bool Verify(string hash, string password) =>
        Hasher.VerifyHashedPassword(null!, hash, password) != PasswordVerificationResult.Failed;
}
