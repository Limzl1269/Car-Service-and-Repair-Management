using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CarServiceAndRepairManagement.Services;

// Profile pictures for customers and staff, stored in wwwroot/uploads/profiles under random names.
public static class ProfilePictures
{
    private const long MaxBytes = 2 * 1024 * 1024;
    private static readonly string[] Extensions = [".jpg", ".jpeg", ".png", ".webp"];

    public static void Validate(IFormFile? file, ModelStateDictionary modelState)
    {
        const string key = "Picture";
        if (file == null) return;
        if (!Extensions.Contains(Path.GetExtension(file.FileName).ToLowerInvariant()))
            modelState.AddModelError(key, "Upload a JPG, PNG or WebP image.");
        else if (file.Length > MaxBytes)
            modelState.AddModelError(key, "The picture must be 2 MB or smaller.");
    }

    // Saves the file and returns its web path, e.g. /uploads/profiles/3f2a....png
    public static async Task<string> SaveAsync(IFormFile file, string webRoot)
    {
        var folder = Path.Combine(webRoot, "uploads", "profiles");
        Directory.CreateDirectory(folder);
        var name = $"{Guid.NewGuid():N}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
        await using var stream = File.Create(Path.Combine(folder, name));
        await file.CopyToAsync(stream);
        return $"/uploads/profiles/{name}";
    }

    public static void Delete(string? webPath, string webRoot)
    {
        if (webPath != null) File.Delete(Path.Combine(webRoot, webPath.TrimStart('/')));
    }
}
