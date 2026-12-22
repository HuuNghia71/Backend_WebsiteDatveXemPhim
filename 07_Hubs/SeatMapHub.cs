using Microsoft.AspNetCore.SignalR;

namespace Backend_WebsiteDatveXemPhim._07_Hubs;

public class SeatMapHub : Hub
{
    public static string GetShowtimeGroup(int suatChieuId) => $"suat-chieu-{suatChieuId}";

    public Task JoinShowtime(int suatChieuId)
    {
        if (suatChieuId <= 0)
        {
            return Task.CompletedTask;
        }

        return Groups.AddToGroupAsync(Context.ConnectionId, GetShowtimeGroup(suatChieuId));
    }

    public Task LeaveShowtime(int suatChieuId)
    {
        if (suatChieuId <= 0)
        {
            return Task.CompletedTask;
        }

        return Groups.RemoveFromGroupAsync(Context.ConnectionId, GetShowtimeGroup(suatChieuId));
    }
}
