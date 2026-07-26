namespace AlRiwaf.Api.Services;

public class UploadStorageService(IConfiguration config, IWebHostEnvironment env)
{
    public string Root
    {
        get
        {
            var configured = config["Upload:Root"];
            if (!string.IsNullOrWhiteSpace(configured))
            {
                var full = Path.GetFullPath(configured, env.ContentRootPath);
                Directory.CreateDirectory(full);
                return full;
            }

            var fallback = Path.Combine(env.ContentRootPath, "wwwroot", "uploads");
            Directory.CreateDirectory(fallback);
            return fallback;
        }
    }

    public async Task<string?> SaveAsync(IFormFile? file, string subFolder)
    {
        if (file is null || file.Length == 0)
            return null;

        var folder = Path.Combine(Root, subFolder);
        Directory.CreateDirectory(folder);

        var ext = Path.GetExtension(file.FileName);
        var fileName = $"{Guid.NewGuid():N}{ext}".ToLowerInvariant();
        var fullPath = Path.Combine(folder, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);
        return fileName;
    }
}
