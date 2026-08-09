using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using AlRiwaf.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Web.Controllers;

[Authorize]
[Route("Admin/Ride")]
public class AdminRideController(AppDbContext db) : Controller
{
    private bool CanEdit =>
        string.Equals(User.FindFirst("level_akses")?.Value, AccessLevels.Edit, StringComparison.OrdinalIgnoreCase);

    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] string? status, [FromQuery] int page = 1)
    {
        ViewBag.CanEdit = CanEdit;
        ViewBag.StatusFilter = status;
        ViewData["Title"] = "Ojek · Driver & Tarif";

        var driversQuery = db.DriverProfiles.AsNoTracking()
            .Include(d => d.AppUser).ThenInclude(u => u.Profile)
            .Include(d => d.Vehicle)
            .AsQueryable();
        if (!string.IsNullOrWhiteSpace(status))
            driversQuery = driversQuery.Where(d => d.Status == status);

        var driversPaged = await driversQuery
            .OrderByDescending(d => d.CreatedAt)
            .Select(d => new AdminDriverRow(
                d.AppUserId,
                d.AppUser.NamaLengkap,
                d.AppUser.Username,
                d.AppUser.Telepon,
                d.AppUser.Email,
                d.Status,
                d.CatatanAdmin,
                d.Vehicle != null ? d.Vehicle.Jenis : null,
                d.Vehicle != null ? d.Vehicle.NomorPolisi : null,
                d.CreatedAt,
                d.ApprovedAt))
            .ToPagedAsync(page);
        this.SetPager(driversPaged);

        var fare = await db.RideFareRules.AsNoTracking().OrderBy(f => f.Id).FirstOrDefaultAsync();
        var recentRides = await db.RideOrders.AsNoTracking()
            .OrderByDescending(r => r.CreatedAt)
            .Take(30)
            .Select(r => new AdminRideRow(
                r.Id, r.Status, r.PickupLabel, r.DestLabel, r.DistanceKm, r.FareAmount,
                r.Passenger.NamaLengkap,
                r.Driver != null ? r.Driver.NamaLengkap : null,
                r.CreatedAt, r.CompletedAt,
                r.Infak != null ? r.Infak.Amount : null))
            .ToListAsync();

        return View("~/Views/Admin/Ride/Index.cshtml", new AdminRideVm(driversPaged.Items, fare, recentRides));
    }

    [HttpPost("Approve/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Approve(int id)
    {
        var d = await db.DriverProfiles.FindAsync(id);
        if (d is null) return NotFound();
        d.Status = DriverStatuses.Approved;
        d.ApprovedAt = DateTimeOffset.UtcNow;
        d.CatatanAdmin = null;
        d.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        TempData["Success"] = "Driver disetujui.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Reject/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Reject(int id, string? catatanAdmin)
    {
        var d = await db.DriverProfiles.FindAsync(id);
        if (d is null) return NotFound();
        d.Status = DriverStatuses.Rejected;
        d.CatatanAdmin = catatanAdmin;
        d.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        TempData["Success"] = "Driver ditolak.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Fare")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> SaveFare(
        decimal baseFare, decimal perKm, decimal minFare,
        int matchRadiusMeters, int matchRadiusMinMeters, int matchRadiusMaxMeters)
    {
        var fare = await db.RideFareRules.OrderBy(f => f.Id).FirstOrDefaultAsync();
        if (fare is null)
        {
            fare = new RideFareRule { Name = "Default", IsActive = true };
            db.RideFareRules.Add(fare);
        }

        fare.BaseFare = baseFare;
        fare.PerKm = perKm;
        fare.MinFare = minFare;
        fare.MatchRadiusMinMeters = Math.Clamp(matchRadiusMinMeters, 100, 1000);
        fare.MatchRadiusMaxMeters = Math.Clamp(matchRadiusMaxMeters, fare.MatchRadiusMinMeters, 2000);
        fare.MatchRadiusMeters = Math.Clamp(matchRadiusMeters, fare.MatchRadiusMinMeters, fare.MatchRadiusMaxMeters);
        fare.IsActive = true;
        fare.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        TempData["Success"] = "Tarif ojek disimpan.";
        return RedirectToAction(nameof(Index));
    }
}

public record AdminDriverRow(
    int AppUserId, string Nama, string Username, string? Telepon, string Email,
    string Status, string? Catatan, string? Jenis, string? Nopol,
    DateTimeOffset CreatedAt, DateTimeOffset? ApprovedAt);

public record AdminRideRow(
    int Id, string Status, string Pickup, string Dest, double DistanceKm, decimal Fare,
    string Passenger, string? Driver, DateTimeOffset CreatedAt, DateTimeOffset? CompletedAt, decimal? Infak);

public record AdminRideVm(List<AdminDriverRow> Drivers, RideFareRule? Fare, List<AdminRideRow> Rides);
