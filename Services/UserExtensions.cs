using System.Security.Claims;

namespace ElectronicRepairSystem.Services;

public static class UserExtensions
{
    // The logged-in user's CustomerId or StaffId (which one depends on their role).
    public static int Id(this ClaimsPrincipal user) => int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
