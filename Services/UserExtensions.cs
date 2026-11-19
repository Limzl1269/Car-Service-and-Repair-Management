using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace CarServiceAndRepairManagement.Services;

public static class UserExtensions
{
    // The logged-in user's CustomerId or StaffId, depending on their role.
    public static int Id(this ClaimsPrincipal user) => int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // role is "Customer" or "Staff". Calling it again refreshes the name shown in the navbar.
    public static Task SignInUserAsync(this HttpContext http, int id, string name, string role) =>
        http.SignInAsync(new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, id.ToString()),
            new Claim(ClaimTypes.Name, name),
            new Claim(ClaimTypes.Role, role),
        ], CookieAuthenticationDefaults.AuthenticationScheme)));
}
