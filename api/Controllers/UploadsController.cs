using AlRiwaf.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlRiwaf.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/uploads")]
public class UploadsController(UploadStorageService uploads) : ControllerBase
{
    [HttpPost("{folder}")]
    [RequestSizeLimit(10_000_000)]
    public async Task<IActionResult> Upload(string folder, IFormFile file)
    {
        if (!AppUserContext.IsAppUser(User) &&
            !string.Equals(User.FindFirst("user_type")?.Value, "admin", StringComparison.OrdinalIgnoreCase) &&
            User.FindFirst("level_akses") is null)
            return Forbid();

        var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "bazar", "shops", "products", "chat" };
        if (!allowed.Contains(folder))
            return BadRequest(new { message = "Folder tidak diizinkan." });

        var name = await uploads.SaveAsync(file, folder);
        if (name is null) return BadRequest(new { message = "File kosong." });
        return Ok(new { fileName = name, url = $"/uploads/{folder}/{name}" });
    }
}
