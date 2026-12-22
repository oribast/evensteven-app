using EvenSteven.Shared.Models;

namespace EvenSteven.Infrastructure.Storage.Repositories.Interfaces
{
    public interface IRoomRepository
    {
        Task<Room?> GetRoomByIdAsync(Guid roomId, CancellationToken cancellationToken = default);
        Task<Room?> GetRoomByInviteCodeAsync(string inviteCode, CancellationToken cancellationToken = default);
        Task<Room> CreateRoomAsync(string title, string? passwordHash = null, CancellationToken cancellationToken = default);
        Task UpdateRoomTitleAsync(Guid roomId, string newTitle, CancellationToken cancellationToken = default);
        Task UpdatePasswordHashAsync(Guid roomId, string? passwordHash, CancellationToken cancellationToken = default);
        Task IncreaseRoomVersionAsync(Guid roomId, CancellationToken cancellationToken = default);
    }
}
