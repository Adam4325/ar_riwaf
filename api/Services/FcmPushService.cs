namespace AlRiwaf.Api.Services;

public interface IFcmPushService
{
    Task SendToUserAsync(int appUserId, string title, string body, IDictionary<string, string>? data = null);
}

/// <summary>Stub FCM — aktifkan setelah service account Firebase disediakan.</summary>
public class FcmPushService(ILogger<FcmPushService> logger, IConfiguration config) : IFcmPushService
{
    public Task SendToUserAsync(int appUserId, string title, string body, IDictionary<string, string>? data = null)
    {
        var credPath = config["Firebase:CredentialsPath"];
        if (string.IsNullOrWhiteSpace(credPath) || !File.Exists(credPath))
        {
            logger.LogInformation(
                "FCM stub (belum ada kredensial). To={UserId} Title={Title} Body={Body} Data={Data}",
                appUserId, title, body, data is null ? "{}" : string.Join(",", data.Select(kv => $"{kv.Key}={kv.Value}")));
            return Task.CompletedTask;
        }

        // TODO: Firebase Admin SDK setelah user menyediakan service account JSON
        logger.LogWarning("FCM credentials ada tetapi Admin SDK belum di-wire. To={UserId}", appUserId);
        return Task.CompletedTask;
    }
}
