namespace AdAgent.Controllers;

// Saves/deletes visual ad images under wwwroot/uploads/ads.
public static class FileStorage
{
    public static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
    public const long MaxBytes = 5 * 1024 * 1024; // 5 MB

    private static string WebRoot(IWebHostEnvironment env) =>
        env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");

    public static string? Validate(IFormFile? file)
    {
        if (file == null || file.Length == 0) return "Please choose an image file.";
        if (file.Length > MaxBytes) return "Image must be 5 MB or smaller.";
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext)) return "Only JPG, PNG, GIF or WEBP images are allowed.";
        return null;
    }

    // Returns the web path, e.g. /uploads/ads/3f2a....png
    public static async Task<string> SaveAsync(IWebHostEnvironment env, IFormFile file)
    {
        var folder = Path.Combine(WebRoot(env), "uploads", "ads");
        Directory.CreateDirectory(folder);
        var fileName = $"{Guid.NewGuid():N}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
        await using var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create);
        await file.CopyToAsync(stream);
        return $"/uploads/ads/{fileName}";
    }

    public static void Delete(IWebHostEnvironment env, string? webPath)
    {
        if (string.IsNullOrWhiteSpace(webPath) || !webPath.StartsWith("/uploads/ads/")) return;
        var fullPath = Path.Combine(WebRoot(env), "uploads", "ads", Path.GetFileName(webPath));
        if (File.Exists(fullPath)) File.Delete(fullPath);
    }
}
