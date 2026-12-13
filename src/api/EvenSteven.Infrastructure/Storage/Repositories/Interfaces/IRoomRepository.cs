using EvenSteven.Shared.Models;

namespace EvenSteven.Infrastructure.Storage.Repositories.Interfaces
{
    public interface IRoomRepository
    {
        Task<Room?> GetRoomByIdAsync(Guid roomId);
        Task<Room?> GetRoomByInviteCodeAsync(string inviteCode);
        Task<Room> CreateRoomAsync(string title, string? passwordHash = null);
        Task UpdateRoomTitleAsync(Guid roomId, string newTitle);
        Task UpdatePasswordHashAsync(Guid roomId, string? passwordHash);
        Task IncreaseRoomVersionAsync(Guid roomId);
    }
}
