using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;

namespace Viatix.API.Hubs
{
    public class NotificationHub : Hub
    {
        // Une al cliente a una sala específica de su viaje
        public async Task JoinTrip(int tripId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"Trip_{tripId}");
        }

        // Permite salir de la sala del viaje
        public async Task LeaveTrip(int tripId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"Trip_{tripId}");
        }
    }
}
