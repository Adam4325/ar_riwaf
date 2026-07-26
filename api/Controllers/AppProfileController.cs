using AlRiwaf.Api.Services;
using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/app/profile")]
public class AppProfileController(AppDbContext db, UploadStorageService uploads) : ControllerBase
{
    public record ProfileUpdateRequest(
        string? NamaLengkap,
        string? Telepon,
        DateOnly? TanggalLahir,
        string? AlamatKtp,
        string? JenisKelamin,
        string? Nik,
        string? FotoProfilFile,
        string? FotoKtpFile);

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();

        var user = await db.AppUsers.AsNoTracking()
            .Include(u => u.Profile)
            .Include(u => u.DriverProfile)
                .ThenInclude(d => d!.Vehicle)
            .FirstOrDefaultAsync(u => u.Id == userId.Value);
        if (user is null) return NotFound();

        var p = user.Profile;
        return Ok(new
        {
            user.Id,
            user.Username,
            user.Email,
            user.NamaLengkap,
            user.Telepon,
            user.Role,
            Profile = p is null ? null : new
            {
                p.FotoProfilFile,
                p.FotoKtpFile,
                p.TanggalLahir,
                p.AlamatKtp,
                p.JenisKelamin,
                p.Nik,
                p.ProfileCompletedAt,
                IsComplete = p.IsComplete
            },
            Driver = user.DriverProfile is null ? null : new
            {
                user.DriverProfile.Status,
                user.DriverProfile.CatatanAdmin,
                user.DriverProfile.ApprovedAt,
                Vehicle = user.DriverProfile.Vehicle is null ? null : new
                {
                    user.DriverProfile.Vehicle.Jenis,
                    user.DriverProfile.Vehicle.NomorPolisi,
                    user.DriverProfile.Vehicle.Merk,
                    user.DriverProfile.Vehicle.Tipe,
                    user.DriverProfile.Vehicle.Tahun,
                    user.DriverProfile.Vehicle.Warna,
                    user.DriverProfile.Vehicle.NomorRangka,
                    user.DriverProfile.Vehicle.NomorMesin,
                    user.DriverProfile.Vehicle.FotoStnkFile
                }
            }
        });
    }

    [HttpPut]
    public async Task<IActionResult> Update([FromBody] ProfileUpdateRequest req)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();

        var user = await db.AppUsers.Include(u => u.Profile).FirstOrDefaultAsync(u => u.Id == userId.Value);
        if (user is null) return NotFound();

        if (!string.IsNullOrWhiteSpace(req.NamaLengkap))
            user.NamaLengkap = req.NamaLengkap.Trim();
        if (req.Telepon is not null)
            user.Telepon = req.Telepon.Trim();
        user.UpdatedAt = DateTimeOffset.UtcNow;

        var p = user.Profile ?? new UserProfile { AppUserId = user.Id };
        if (user.Profile is null) db.UserProfiles.Add(p);

        if (req.TanggalLahir is not null) p.TanggalLahir = req.TanggalLahir;
        if (req.AlamatKtp is not null) p.AlamatKtp = req.AlamatKtp.Trim();
        if (req.JenisKelamin is not null)
        {
            var jk = req.JenisKelamin.Trim().ToUpperInvariant();
            p.JenisKelamin = jk switch
            {
                "L" or "LAKI" or "LAKI-LAKI" or "M" => JenisKelaminValues.LakiLaki,
                "P" or "PEREMPUAN" or "F" => JenisKelaminValues.Perempuan,
                _ => null
            };
            if (p.JenisKelamin is null)
                return BadRequest(new { message = "Jenis kelamin harus L atau P." });
        }
        if (req.Nik is not null) p.Nik = req.Nik.Trim();
        if (!string.IsNullOrWhiteSpace(req.FotoProfilFile)) p.FotoProfilFile = req.FotoProfilFile;
        if (!string.IsNullOrWhiteSpace(req.FotoKtpFile)) p.FotoKtpFile = req.FotoKtpFile;

        if (p.IsComplete && p.ProfileCompletedAt is null)
            p.ProfileCompletedAt = DateTimeOffset.UtcNow;
        p.UpdatedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync();
        return await Get();
    }

    [HttpPost("upload/{kind}")]
    [RequestSizeLimit(8_000_000)]
    public async Task<IActionResult> Upload(string kind, IFormFile file)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();

        kind = kind.ToLowerInvariant();
        if (kind is not ("foto" or "ktp" or "stnk"))
            return BadRequest(new { message = "kind harus foto, ktp, atau stnk." });

        var folder = kind switch
        {
            "foto" => "profiles",
            "ktp" => "ktp",
            _ => "stnk"
        };
        var name = await uploads.SaveAsync(file, folder);
        if (name is null) return BadRequest(new { message = "Upload gagal." });

        if (kind is "foto" or "ktp")
        {
            var p = await db.UserProfiles.FirstOrDefaultAsync(x => x.AppUserId == userId.Value);
            if (p is null)
            {
                p = new UserProfile { AppUserId = userId.Value };
                db.UserProfiles.Add(p);
            }
            if (kind == "foto") p.FotoProfilFile = name;
            else p.FotoKtpFile = name;
            if (p.IsComplete && p.ProfileCompletedAt is null)
                p.ProfileCompletedAt = DateTimeOffset.UtcNow;
            p.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync();
        }

        return Ok(new { fileName = name, url = $"/uploads/{folder}/{name}" });
    }
}
