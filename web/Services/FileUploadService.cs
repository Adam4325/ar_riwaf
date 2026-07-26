namespace AlRiwaf.Web.Services;

public class FileUploadService(IWebHostEnvironment env)
{
    private readonly string _uploadRoot = Path.Combine(env.WebRootPath, "uploads");

    public async Task<string?> SaveAsync(IFormFile? file, string subFolder)
    {
        if (file is null || file.Length == 0)
            return null;

        var folder = Path.Combine(_uploadRoot, subFolder);
        Directory.CreateDirectory(folder);

        var ext = Path.GetExtension(file.FileName);
        var fileName = $"{Guid.NewGuid():N}{ext}".ToLowerInvariant();
        var fullPath = Path.Combine(folder, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return fileName;
    }

    public string GetPublicPath(string subFolder, string? fileName)
        => string.IsNullOrWhiteSpace(fileName) ? string.Empty : $"/uploads/{subFolder}/{fileName}";
}
