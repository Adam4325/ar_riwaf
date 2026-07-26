namespace AlRiwaf.Data.Entities;

public class UserProfile
{
    public int AppUserId { get; set; }
    public AppUser AppUser { get; set; } = null!;
    public string? FotoProfilFile { get; set; }
    public string? FotoKtpFile { get; set; }
    public DateOnly? TanggalLahir { get; set; }
    public string? AlamatKtp { get; set; }
    public string? JenisKelamin { get; set; }
    public string? Nik { get; set; }
    public DateTimeOffset? ProfileCompletedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public bool IsComplete =>
        !string.IsNullOrWhiteSpace(FotoProfilFile)
        && !string.IsNullOrWhiteSpace(FotoKtpFile)
        && TanggalLahir is not null
        && !string.IsNullOrWhiteSpace(AlamatKtp)
        && !string.IsNullOrWhiteSpace(JenisKelamin);
}

public static class JenisKelaminValues
{
    public const string LakiLaki = "L";
    public const string Perempuan = "P";
}

public class DriverProfile
{
    public int AppUserId { get; set; }
    public AppUser AppUser { get; set; } = null!;
    public string Status { get; set; } = DriverStatuses.Pending;
    public string? CatatanAdmin { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DriverVehicle? Vehicle { get; set; }
    public DriverPresence? Presence { get; set; }
}

public static class DriverStatuses
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
    public const string Suspended = "Suspended";
}

public class DriverVehicle
{
    public int AppUserId { get; set; }
    public DriverProfile Driver { get; set; } = null!;
    public string Jenis { get; set; } = VehicleJenis.Motor;
    public string NomorPolisi { get; set; } = string.Empty;
    public string? Merk { get; set; }
    public string? Tipe { get; set; }
    public int? Tahun { get; set; }
    public string? Warna { get; set; }
    public string? NomorRangka { get; set; }
    public string? NomorMesin { get; set; }
    public string? FotoStnkFile { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public static class VehicleJenis
{
    public const string Motor = "Motor";
    public const string Mobil = "Mobil";
}

public class DriverPresence
{
    public int AppUserId { get; set; }
    public DriverProfile Driver { get; set; } = null!;
    public bool IsOnline { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class RideFareRule
{
    public int Id { get; set; }
    public string Name { get; set; } = "Default";
    public decimal BaseFare { get; set; }
    public decimal PerKm { get; set; }
    public decimal MinFare { get; set; }
    public int MatchRadiusMinMeters { get; set; } = 200;
    public int MatchRadiusMaxMeters { get; set; } = 300;
    public int MatchRadiusMeters { get; set; } = 250;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class RideOrder
{
    public int Id { get; set; }
    public int PassengerId { get; set; }
    public AppUser Passenger { get; set; } = null!;
    public int? DriverId { get; set; }
    public AppUser? Driver { get; set; }

    public double PickupLat { get; set; }
    public double PickupLng { get; set; }
    public string PickupLabel { get; set; } = string.Empty;
    public double DestLat { get; set; }
    public double DestLng { get; set; }
    public string DestLabel { get; set; } = string.Empty;

    public double DistanceKm { get; set; }
    public decimal FareAmount { get; set; }
    public string Status { get; set; } = RideStatuses.Searching;
    public string PaymentMethod { get; set; } = "Cash";

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? AcceptedAt { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }

    public ICollection<RideLocationPing> LocationPings { get; set; } = new List<RideLocationPing>();
    public RideInfak? Infak { get; set; }
}

public static class RideStatuses
{
    public const string Searching = "Searching";
    public const string Accepted = "Accepted";
    public const string DriverArriving = "DriverArriving";
    public const string InTrip = "InTrip";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";
}

public class RideLocationPing
{
    public long Id { get; set; }
    public int RideOrderId { get; set; }
    public RideOrder RideOrder { get; set; } = null!;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public DateTimeOffset RecordedAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>Riwayat posisi driver (append tiap gerak) — live tracking & playback admin.</summary>
public class LastPosition
{
    public long Id { get; set; }
    public int DriverId { get; set; }
    public int OrderId { get; set; }
    /// <summary>Penumpang</summary>
    public int UserId { get; set; }
    public string JenisKendaraan { get; set; } = VehicleJenis.Motor;
    public double Lat { get; set; }
    public double Lon { get; set; }
    public DateTimeOffset GpsTime { get; set; } = DateTimeOffset.UtcNow;
    public string? Addr { get; set; }
    /// <summary>Kecepatan km/jam (estimasi dari ping sebelumnya).</summary>
    public double Speed { get; set; }
}

public class RideInfak
{
    public int RideOrderId { get; set; }
    public RideOrder RideOrder { get; set; } = null!;
    public decimal Amount { get; set; }
    public DateTimeOffset PaidAt { get; set; } = DateTimeOffset.UtcNow;
    public bool EmailSent { get; set; }
}
