using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

namespace ALARBA_SITIN_SYSTEM.Hubs
{
    [Authorize]
    public class LiveUpdatesHub : Hub
    {
        public override async Task OnConnectedAsync()
        {
            if (Context.User?.IsInRole("Admin") == true)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, "Admins");
            }

            if (Context.User?.IsInRole("Student") == true)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, "Students");
            }

            var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrWhiteSpace(userId))
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, $"User:{userId}");
            }

            await base.OnConnectedAsync();
        }
    }
}
