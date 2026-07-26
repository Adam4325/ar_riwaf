using AlRiwaf.Api.Services;
using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/app/driver")]
public class AppDriverController(AppDbContext db, RideService rides) : ControllerBase
{
    public record VehicleRequest(
        string Jenis, string NomorPolisi, string? Merk, string? Tipe,
        int? Tahun, string? Warna, string? NomorRangka, string? NomorMesin, string? FotoStnkFile);

    public record PresenceRequest(bool IsOnline, double Latitude, double Longitude);

    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();

        var d = await db.DriverProfiles.AsNoTracking()
            .Include(x => x.Vehicle)
            .Include(x => x.Presence)
            .FirstOrDefaultAsync(x => x.AppUserId == userId.Value);

        if (d is null) return Ok(new { status = (string?)null, applied = false });

        return Ok(new
        {
            applied = true,
            d.Status,
            d.CatatanAdmin,
            d.ApprovedAt,
            Vehicle = d.Vehicle is null ? null : new
            {
                d.Vehicle.Jenis,
                d.Vehicle.NomorPolisi,
                d.Vehicle.Merk,
                d.Vehicle.Tipe,
                d.Vehicle.Tahun,
                d.Vehicle.Warna,
                d.Vehicle.NomorRangka,
                d.Vehicle.NomorMesin,
                d.Vehicle.FotoStnkFile
            },
            Presence = d.Presence is null ? null : new
            {
                d.Presence.IsOnline,
                d.Presence.Latitude,
                d.Presence.Longitude,
                d.Presence.UpdatedAt
            }
        });
    }

    [HttpPost("apply")]
    public async Task<IActionResult> Apply()
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();

        if (!await rides.EnsureProfileCompleteAsync(userId.Value))
            return BadRequest(new { message = "Lengkapi profil KYC (foto, KTP, tgl lahir, alamat, jenis kelamin) dulu." });

        var existing = await db.DriverProfiles.FirstOrDefaultAsync(x => x.AppUserId == userId.Value);
        if (existing is not null)
        {
            if (existing.Status == DriverStatuses.Rejected)
            {
                existing.Status = DriverStatuses.Pending;
                existing.CatatanAdmin = null;
                existing.UpdatedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync();
            }
            return Ok(new { existing.Status, message = "Pengajuan driver sudah ada." });
        }

        db.DriverProfiles.Add(new DriverProfile
        {
            AppUserId = userId.Value,
            Status = DriverStatuses.Pending,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();
        return Ok(new { status = DriverStatuses.Pending, message = "Pengajuan driver dikirim. Menunggu approve admin." });
    }

    [HttpPut("vehicle")]
    public async Task<IActionResult> UpsertVehicle([FromBody] VehicleRequest req)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();

        var driver = await db.DriverProfiles.Include(d => d.Vehicle)
            .FirstOrDefaultAsync(d => d.AppUserId == userId.Value);
        if (driver is null) return BadRequest(new { message = "Ajukan jadi driver dulu." });
        if (driver.Status != DriverStatuses.Approved)
            return BadRequest(new { message = "Driver belum di-approve admin." });

        var jenis = (req.Jenis ?? "").Trim();
        if (jenis is not (VehicleJenis.Motor or VehicleJenis.Mobil))
            return BadRequest(new { message = "Jenis kendaraan harus Motor atau Mobil." });
        if (string.IsNullOrWhiteSpace(req.NomorPolisi))
            return BadRequest(new { message = "Nomor polisi wajib." });

        var v = driver.Vehicle ?? new DriverVehicle { AppUserId = userId.Value };
        if (driver.Vehicle is null) db.DriverVehicles.Add(v);

        v.Jenis = jenis;
        v.NomorPolisi = req.NomorPolisi.Trim().ToUpperInvariant();
        v.Merk = req.Merk?.Trim();
        v.Tipe = req.Tipe?.Trim();
        v.Tahun = req.Tahun;
        v.Warna = req.Warna?.Trim();
        v.NomorRangka = req.NomorRangka?.Trim();
        v.NomorMesin = req.NomorMesin?.Trim();
        if (!string.IsNullOrWhiteSpace(req.FotoStnkFile)) v.FotoStnkFile = req.FotoStnkFile;
        v.UpdatedAt = DateTimeOffset.UtcNow;
        driver.UpdatedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync();
        return await Me();
    }

    [HttpPut("presence")]
    public async Task<IActionResult> Presence([FromBody] PresenceRequest req)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();

        var driver = await db.DriverProfiles.Include(d => d.Vehicle).Include(d => d.Presence)
            .FirstOrDefaultAsync(d => d.AppUserId == userId.Value);
        if (driver is null || driver.Status != DriverStatuses.Approved)
            return BadRequest(new { message = "Hanya driver Approved yang bisa online." });
        if (req.IsOnline && driver.Vehicle is null)
            return BadRequest(new { message = "Isi data kendaraan STNK dulu sebelum online." });

        var p = driver.Presence ?? new DriverPresence { AppUserId = userId.Value };
        if (driver.Presence is null) db.DriverPresences.Add(p);

        p.IsOnline = req.IsOnline;
        p.Latitude = req.Latitude;
        p.Longitude = req.Longitude;
        p.UpdatedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync();
        return Ok(new { p.IsOnline, p.Latitude, p.Longitude, p.UpdatedAt });
    }
}
