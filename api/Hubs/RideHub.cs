using System.Security.Claims;
using AlRiwaf.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace AlRiwaf.Api.Hubs;

[Authorize]
public class RideHub : Hub
{
    public static string UserGroup(int userId) => $"user:{userId}";
    public static string RideGroup(int rideId) => $"ride:{rideId}";

    public override async Task OnConnectedAsync()
    {
        var userId = AppUserContext.GetAppUserId(Context.User!);
        if (userId is int id)
            await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(id));
        await base.OnConnectedAsync();
    }

    public Task JoinRide(int rideId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, RideGroup(rideId));

    public Task LeaveRide(int rideId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, RideGroup(rideId));
}
