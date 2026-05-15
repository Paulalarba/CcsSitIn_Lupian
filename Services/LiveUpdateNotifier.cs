using ALARBA_SITIN_SYSTEM.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace ALARBA_SITIN_SYSTEM.Services
{
    public class LiveUpdateNotifier
    {
        private readonly IHubContext<LiveUpdatesHub> _hubContext;

        public LiveUpdateNotifier(IHubContext<LiveUpdatesHub> hubContext)
        {
            _hubContext = hubContext;
        }

        public Task AdminDataChangedAsync(string reason) =>
            _hubContext.Clients.Group("Admins").SendAsync("adminDataChanged", new
            {
                reason,
                at = DateTime.UtcNow
            });

        public Task StudentDataChangedAsync(string userId, string reason) =>
            _hubContext.Clients.Group($"User:{userId}").SendAsync("studentDataChanged", new
            {
                reason,
                at = DateTime.UtcNow
            });

        public Task AnnouncementChangedAsync(string audience) =>
            _hubContext.Clients.All.SendAsync("announcementChanged", new
            {
                audience,
                at = DateTime.UtcNow
            });
    }
}
