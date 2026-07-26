using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using AlRiwaf.Api.Hubs;

namespace AlRiwaf.Api.Services;

public class RideService(
    AppDbContext db,
    IHubContext<RideHub> hub,
    IFcmPushService fcm,
    IEmailSender email,
    IConfiguration config,
    IHostEnvironment env,
    ILogger<RideService> logger)
{
    public const decimal MinInfak = 1000m;

    /// <summary>Development only: auto-assign driver agar emulator bisa lanjut tanpa driver online.</summary>
    public bool IsDevAutoAssign =>
        env.IsDevelopment() &&
        string.Equals(config["Ride:DevAutoAssign"], "true", StringComparison.OrdinalIgnoreCase);

    public async Task<RideFareRule> GetActiveFareAsync()
    {
        var rule = await db.RideFareRules.AsNoTracking()
            .Where(r => r.IsActive)
            .OrderBy(r => r.Id)
            .FirstOrDefaultAsync();
        if (rule is not null) return rule;

        rule = new RideFareRule
        {
            Name = "Default",
            BaseFare = 8000,
            PerKm = 3500,
            MinFare = 10000,
            MatchRadiusMinMeters = 200,
            MatchRadiusMaxMeters = 300,
            MatchRadiusMeters = 250,
            IsActive = true,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        db.RideFareRules.Add(rule);
        await db.SaveChangesAsync();
        return rule;
    }

    public static decimal CalcFare(RideFareRule rule, double distanceKm)
    {
        var fare = rule.BaseFare + (decimal)distanceKm * rule.PerKm;
        if (fare < rule.MinFare) fare = rule.MinFare;
        return Math.Round(fare, 0);
    }

    public int ClampRadius(RideFareRule rule, int? requested)
    {
        var r = requested ?? rule.MatchRadiusMeters;
        return Math.Clamp(r, rule.MatchRadiusMinMeters, rule.MatchRadiusMaxMeters);
    }

    public async Task<bool> EnsureProfileCompleteAsync(int userId)
    {
        var p = await db.UserProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.AppUserId == userId);
        return p?.IsComplete == true;
    }

    public async Task<List<int>> FindNearbyDriverIdsAsync(double lat, double lng, int radiusMeters)
    {
        var online = await db.DriverPresences.AsNoTracking()
            .Where(p => p.IsOnline
                        && p.Driver.Status == DriverStatuses.Approved
                        && p.Driver.Vehicle != null)
            .Select(p => new { p.AppUserId, p.Latitude, p.Longitude })
            .ToListAsync();

        return online
            .Where(p => GeoMath.HaversineMeters(lat, lng, p.Latitude, p.Longitude) <= radiusMeters)
            .Select(p => p.AppUserId)
            .ToList();
    }

    /// <summary>Siapkan driver seed (default penjual1) Approved + kendaraan + lokasi dekat jemput.</summary>
    public async Task<int?> EnsureDevDriverAsync(double nearLat, double nearLng)
    {
        var username = config["Ride:DevDriverUsername"] ?? "penjual1";
        var user = await db.AppUsers.FirstOrDefaultAsync(u => u.Username == username);
        if (user is null)
        {
            logger.LogWarning("DevAutoAssign: user {User} tidak ada. Seed bazar dulu.", username);
            return null;
        }

        var now = DateTimeOffset.UtcNow;
        var profile = await db.UserProfiles.FirstOrDefaultAsync(p => p.AppUserId == user.Id);
        if (profile is null)
        {
            profile = new UserProfile
            {
                AppUserId = user.Id,
                // Foto null → UI pakai avatar inisial (hindari 404 file palsu)
                FotoProfilFile = null,
                FotoKtpFile = "dev-ktp.png",
                TanggalLahir = new DateOnly(1990, 1, 1),
                AlamatKtp = "Jl. Dev Driver, Jakarta",
                JenisKelamin = JenisKelaminValues.LakiLaki,
                ProfileCompletedAt = now,
                UpdatedAt = now
            };
            db.UserProfiles.Add(profile);
        }
        else if (profile.FotoProfilFile is "dev-driver.png")
        {
            profile.FotoProfilFile = null;
            profile.UpdatedAt = now;
        }

        var driver = await db.DriverProfiles.Include(d => d.Vehicle).Include(d => d.Presence)
            .FirstOrDefaultAsync(d => d.AppUserId == user.Id);
        if (driver is null)
        {
            driver = new DriverProfile
            {
                AppUserId = user.Id,
                Status = DriverStatuses.Approved,
                ApprovedAt = now,
                CreatedAt = now,
                UpdatedAt = now
            };
            db.DriverProfiles.Add(driver);
        }
        else if (driver.Status != DriverStatuses.Approved)
        {
            driver.Status = DriverStatuses.Approved;
            driver.ApprovedAt = now;
            driver.UpdatedAt = now;
        }

        if (driver.Vehicle is null)
        {
            db.DriverVehicles.Add(new DriverVehicle
            {
                AppUserId = user.Id,
                Jenis = VehicleJenis.Motor,
                NomorPolisi = "B 1234 DEV",
                Merk = "Honda",
                Tipe = "Vario",
                Warna = "Hitam",
                Tahun = 2022,
                UpdatedAt = now
            });
        }

        var presence = await db.DriverPresences.FirstOrDefaultAsync(p => p.AppUserId == user.Id);
        // Geser sedikit dari jemput agar marker driver terlihat beda
        var dLat = nearLat + 0.0015;
        var dLng = nearLng + 0.001;
        if (presence is null)
        {
            db.DriverPresences.Add(new DriverPresence
            {
                AppUserId = user.Id,
                IsOnline = true,
                Latitude = dLat,
                Longitude = dLng,
                UpdatedAt = now
            });
        }
        else
        {
            presence.IsOnline = true;
            presence.Latitude = dLat;
            presence.Longitude = dLng;
            presence.UpdatedAt = now;
        }

        await db.SaveChangesAsync();
        return user.Id;
    }

    /// <summary>Jika ride masih Searching dan DevAutoAssign aktif → assign driver seed.</summary>
    public async Task<bool> TryDevAutoAssignAsync(RideOrder ride)
    {
        if (!IsDevAutoAssign) return false;
        if (ride.Status != RideStatuses.Searching || ride.DriverId is not null) return false;

        var driverId = await EnsureDevDriverAsync(ride.PickupLat, ride.PickupLng);
        if (driverId is null) return false;
        if (driverId == ride.PassengerId)
        {
            logger.LogWarning("DevAutoAssign: driver sama dengan penumpang, skip.");
            return false;
        }

        var updated = await db.RideOrders
            .Where(r => r.Id == ride.Id && r.Status == RideStatuses.Searching && r.DriverId == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.DriverId, driverId.Value)
                .SetProperty(r => r.Status, RideStatuses.Accepted)
                .SetProperty(r => r.AcceptedAt, DateTimeOffset.UtcNow)
                .SetProperty(r => r.UpdatedAt, DateTimeOffset.UtcNow));

        if (updated == 0) return false;

        var assigned = await db.RideOrders.FirstAsync(r => r.Id == ride.Id);
        ride.DriverId = assigned.DriverId;
        ride.Status = assigned.Status;
        ride.AcceptedAt = assigned.AcceptedAt;
        ride.UpdatedAt = assigned.UpdatedAt;

        logger.LogInformation("DevAutoAssign: ride {RideId} → driver {DriverId}", ride.Id, driverId);

        var presence = await db.DriverPresences.AsNoTracking()
            .FirstOrDefaultAsync(p => p.AppUserId == driverId.Value);
        var initLat = presence?.Latitude ?? assigned.PickupLat + 0.0015;
        var initLng = presence?.Longitude ?? assigned.PickupLng + 0.001;
        await UpsertLastPositionAsync(assigned, initLat, initLng, DateTimeOffset.UtcNow, 0, assigned.PickupLabel);
        await db.SaveChangesAsync();

        await BroadcastRideAsync(assigned, "RideAccepted");
        await fcm.SendToUserAsync(assigned.PassengerId, "Driver ditemukan (DEV)",
            "Bypass development — driver seed otomatis.",
            new Dictionary<string, string> { ["type"] = "ride_accepted", ["rideId"] = assigned.Id.ToString() });
        return true;
    }

    /// <summary>Append posisi ke last_position (riwayat tiap gerak, untuk live + playback admin).</summary>
    public async Task UpsertLastPositionAsync(
        RideOrder ride,
        double lat,
        double lon,
        DateTimeOffset gpsTime,
        double? speedKmh = null,
        string? addr = null)
    {
        if (ride.DriverId is null) return;

        var jenis = await db.DriverVehicles.AsNoTracking()
            .Where(v => v.AppUserId == ride.DriverId.Value)
            .Select(v => v.Jenis)
            .FirstOrDefaultAsync() ?? VehicleJenis.Motor;

        var prev = await db.LastPositions.AsNoTracking()
            .Where(p => p.OrderId == ride.Id)
            .OrderByDescending(p => p.GpsTime)
            .Select(p => new { p.Lat, p.Lon, p.GpsTime })
            .FirstOrDefaultAsync();

        double speed = speedKmh ?? 0;
        if (speedKmh is null && prev is not null)
        {
            var hours = (gpsTime - prev.GpsTime).TotalHours;
            if (hours > 1e-6)
            {
                var km = GeoMath.HaversineKm(prev.Lat, prev.Lon, lat, lon);
                speed = Math.Clamp(Math.Round(km / hours, 1), 0, 120);
            }
        }

        var address = string.IsNullOrWhiteSpace(addr)
            ? (ride.Status == RideStatuses.InTrip ? ride.DestLabel : ride.PickupLabel)
            : addr.Trim();
        if (address.Length > 500) address = address[..500];

        db.LastPositions.Add(new LastPosition
        {
            DriverId = ride.DriverId.Value,
            OrderId = ride.Id,
            UserId = ride.PassengerId,
            JenisKendaraan = jenis,
            Lat = lat,
            Lon = lon,
            GpsTime = gpsTime,
            Addr = address,
            Speed = speed
        });
    }

    /// <summary>
    /// Dev: gerakkan driver ke jemput lalu tujuan + naikkan status otomatis.
    /// Boleh dipanggil penumpang saat DevAutoAssign (emulator 1 device).
    /// </summary>
    public async Task<object?> DevSimulateTickAsync(int rideId)
    {
        if (!IsDevAutoAssign) return null;

        var ride = await db.RideOrders.FirstOrDefaultAsync(r => r.Id == rideId);
        if (ride is null || ride.DriverId is null) return null;
        if (ride.Status is RideStatuses.Completed or RideStatuses.Cancelled or RideStatuses.Searching)
            return await BuildRideDtoAsync(rideId);

        var presence = await db.DriverPresences.FirstOrDefaultAsync(p => p.AppUserId == ride.DriverId.Value);
        double lat = presence?.Latitude ?? ride.PickupLat + 0.002;
        double lng = presence?.Longitude ?? ride.PickupLng + 0.002;

        var lastPing = await db.RideLocationPings.AsNoTracking()
            .Where(p => p.RideOrderId == rideId)
            .OrderByDescending(p => p.RecordedAt)
            .Select(p => new { p.Latitude, p.Longitude })
            .FirstOrDefaultAsync();
        if (lastPing is not null)
        {
            lat = lastPing.Latitude;
            lng = lastPing.Longitude;
        }

        var goingToPickup = ride.Status is RideStatuses.Accepted or RideStatuses.DriverArriving;
        var targetLat = goingToPickup ? ride.PickupLat : ride.DestLat;
        var targetLng = goingToPickup ? ride.PickupLng : ride.DestLng;

        var distM = GeoMath.HaversineMeters(lat, lng, targetLat, targetLng);
        const double stepFraction = 0.22;
        if (distM < 45)
        {
            lat = targetLat;
            lng = targetLng;
        }
        else
        {
            lat += (targetLat - lat) * stepFraction;
            lng += (targetLng - lng) * stepFraction;
        }

        var gpsTime = DateTimeOffset.UtcNow;
        db.RideLocationPings.Add(new RideLocationPing
        {
            RideOrderId = rideId,
            Latitude = lat,
            Longitude = lng,
            RecordedAt = gpsTime
        });

        await UpsertLastPositionAsync(ride, lat, lng, gpsTime);

        if (presence is not null)
        {
            presence.Latitude = lat;
            presence.Longitude = lng;
            presence.IsOnline = false;
            presence.UpdatedAt = gpsTime;
        }

        var arrived = GeoMath.HaversineMeters(lat, lng, targetLat, targetLng) < 50;
        if (arrived)
        {
            if (ride.Status == RideStatuses.Accepted)
            {
                ride.Status = RideStatuses.DriverArriving;
                ride.UpdatedAt = DateTimeOffset.UtcNow;
            }
            else if (ride.Status == RideStatuses.DriverArriving)
            {
                ride.Status = RideStatuses.InTrip;
                ride.StartedAt = DateTimeOffset.UtcNow;
                ride.UpdatedAt = DateTimeOffset.UtcNow;
            }
            else if (ride.Status == RideStatuses.InTrip)
            {
                ride.Status = RideStatuses.Completed;
                ride.CompletedAt = DateTimeOffset.UtcNow;
                ride.UpdatedAt = DateTimeOffset.UtcNow;
            }
        }

        await db.SaveChangesAsync();

        var pingPayload = new { rideId, latitude = lat, longitude = lng, at = DateTimeOffset.UtcNow };
        await hub.Clients.Group(RideHub.RideGroup(rideId)).SendAsync("DriverLocationPing", pingPayload);
        await hub.Clients.Group(RideHub.UserGroup(ride.PassengerId)).SendAsync("DriverLocationPing", pingPayload);

        if (arrived)
        {
            await BroadcastRideAsync(ride, ride.Status == RideStatuses.Completed ? "InfakRequested" : "RideStatus");
            if (ride.Status == RideStatuses.Completed)
            {
                await fcm.SendToUserAsync(ride.PassengerId, "Perjalanan selesai",
                    $"Silakan berinfak (min Rp {MinInfak:N0}).",
                    new Dictionary<string, string> { ["type"] = "ride_infak", ["rideId"] = ride.Id.ToString() });
            }
        }

        return new
        {
            ride = await BuildRideDtoAsync(rideId),
            driverLat = lat,
            driverLng = lng,
            status = ride.Status
        };
    }

    public async Task NotifyDriversOfferedAsync(RideOrder ride, IEnumerable<int> driverIds)
    {
        var payload = new
        {
            ride.Id,
            ride.PickupLat,
            ride.PickupLng,
            ride.PickupLabel,
            ride.DestLat,
            ride.DestLng,
            ride.DestLabel,
            ride.DistanceKm,
            ride.FareAmount,
            ride.Status
        };
        foreach (var id in driverIds.Distinct())
        {
            await hub.Clients.Group(RideHub.UserGroup(id)).SendAsync("RideOffered", payload);
            await fcm.SendToUserAsync(id, "Order ojek baru",
                $"{ride.PickupLabel} → {ride.DestLabel} · Rp {ride.FareAmount:N0}",
                new Dictionary<string, string> { ["type"] = "ride_offered", ["rideId"] = ride.Id.ToString() });
        }
    }

    public async Task BroadcastRideAsync(RideOrder ride, string eventName, object? extra = null)
    {
        var dto = await BuildRideDtoAsync(ride.Id);
        if (dto is null) return;
        var payload = extra is null ? dto : new { ride = dto, extra };
        await hub.Clients.Group(RideHub.RideGroup(ride.Id)).SendAsync(eventName, payload);
        await hub.Clients.Group(RideHub.UserGroup(ride.PassengerId)).SendAsync(eventName, payload);
        if (ride.DriverId is int did)
            await hub.Clients.Group(RideHub.UserGroup(did)).SendAsync(eventName, payload);
    }

    public async Task<object?> BuildRideDtoAsync(int rideId)
    {
        var r = await db.RideOrders.AsNoTracking()
            .Where(x => x.Id == rideId)
            .Select(x => new
            {
                x.Id,
                x.PassengerId,
                PassengerName = x.Passenger.NamaLengkap,
                PassengerPhone = x.Passenger.Telepon,
                x.DriverId,
                DriverName = x.Driver != null ? x.Driver.NamaLengkap : null,
                DriverPhone = x.Driver != null ? x.Driver.Telepon : null,
                DriverFoto = x.Driver != null && x.Driver.Profile != null ? x.Driver.Profile.FotoProfilFile : null,
                NomorPolisi = x.Driver != null && x.Driver.DriverProfile != null && x.Driver.DriverProfile.Vehicle != null
                    ? x.Driver.DriverProfile.Vehicle.NomorPolisi : null,
                JenisKendaraan = x.Driver != null && x.Driver.DriverProfile != null && x.Driver.DriverProfile.Vehicle != null
                    ? x.Driver.DriverProfile.Vehicle.Jenis : null,
                Merk = x.Driver != null && x.Driver.DriverProfile != null && x.Driver.DriverProfile.Vehicle != null
                    ? x.Driver.DriverProfile.Vehicle.Merk : null,
                Tipe = x.Driver != null && x.Driver.DriverProfile != null && x.Driver.DriverProfile.Vehicle != null
                    ? x.Driver.DriverProfile.Vehicle.Tipe : null,
                Warna = x.Driver != null && x.Driver.DriverProfile != null && x.Driver.DriverProfile.Vehicle != null
                    ? x.Driver.DriverProfile.Vehicle.Warna : null,
                x.PickupLat,
                x.PickupLng,
                x.PickupLabel,
                x.DestLat,
                x.DestLng,
                x.DestLabel,
                x.DistanceKm,
                x.FareAmount,
                x.Status,
                x.PaymentMethod,
                x.CreatedAt,
                x.AcceptedAt,
                x.StartedAt,
                x.CompletedAt,
                InfakAmount = x.Infak != null ? (decimal?)x.Infak.Amount : null,
                InfakPaid = x.Infak != null
            })
            .FirstOrDefaultAsync();
        return r;
    }

    public async Task SendBillEmailAsync(RideOrder ride, decimal infak)
    {
        var user = await db.AppUsers.AsNoTracking().FirstOrDefaultAsync(u => u.Id == ride.PassengerId);
        if (user is null || string.IsNullOrWhiteSpace(user.Email)) return;

        var total = ride.FareAmount + infak;
        var html = $"""
            <h2>Bill Ojek Al-RIWAF</h2>
            <p>Halo {System.Net.WebUtility.HtmlEncode(user.NamaLengkap)},</p>
            <p>Berikut ringkasan perjalanan Anda:</p>
            <ul>
              <li>Dari: {System.Net.WebUtility.HtmlEncode(ride.PickupLabel)}</li>
              <li>Ke: {System.Net.WebUtility.HtmlEncode(ride.DestLabel)}</li>
              <li>Jarak: {ride.DistanceKm:0.00} km</li>
              <li>Tarif: Rp {ride.FareAmount:N0}</li>
              <li>Infak: Rp {infak:N0}</li>
              <li><strong>Total: Rp {total:N0}</strong></li>
              <li>Bayar: {ride.PaymentMethod}</li>
            </ul>
            <p>Terima kasih telah menggunakan Ojek Al-RIWAF.</p>
            """;
        try
        {
            await email.SendAsync(user.Email, $"Bill Ojek #{ride.Id} — Al-RIWAF", html);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Gagal kirim bill email ride {RideId}", ride.Id);
        }
    }
}
