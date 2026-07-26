namespace AlRiwaf.Api.Services;

public static class GeoMath
{
    public static double HaversineKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371;
        var dLat = DegreesToRadians(lat2 - lat1);
        var dLon = DegreesToRadians(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(DegreesToRadians(lat1)) * Math.Cos(DegreesToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    public static double HaversineMeters(double lat1, double lon1, double lat2, double lon2) =>
        HaversineKm(lat1, lon1, lat2, lon2) * 1000;

    private static double DegreesToRadians(double deg) => deg * Math.PI / 180;
}
