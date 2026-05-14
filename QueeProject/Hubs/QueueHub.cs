using Microsoft.AspNetCore.SignalR;

namespace QueeProject.Hubs
{
    public class QueeHub : Hub
    {
        // Client suit son ticket via son token unique
        public async Task TrackTicket(string token)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"ticket_{token}");
        }
        public async Task JoinAdmin()
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, "admins");
        }
        // Agent rejoint son guichet
        public async Task JoinCounter(string counterId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"counter_{counterId}");
        }

        // Tout le monde suit un service
        public async Task JoinService(string serviceId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"service_{serviceId}");
        }

        // Allow clients to join a group specific to their user id so server can target them
        public async Task JoinUser(string userId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{userId}");
        }
    }
}