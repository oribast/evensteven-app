using EvenSteven.Shared.Models;

namespace EvenSteven.Infrastructure.Storage.Repositories.Interfaces
{
    public interface IRoomRepository
    {
        Task<Room?> GetByIdAsync(Guid roomId, CancellationToken cancellationToken = default);
        Task<Room?> GetByInviteCodeAsync(string inviteCode, CancellationToken cancellationToken = default);
        Task<Room> CreateAsync(string title, string? passwordHash = null, CancellationToken cancellationToken = default);
        Task UpdateTitleAsync(Guid roomId, string newTitle, CancellationToken cancellationToken = default);
        Task UpdatePasswordHashAsync(Guid roomId, string? newPasswordHash, CancellationToken cancellationToken = default);
        Task IncreaseVersionAsync(Guid roomId, CancellationToken cancellationToken = default);
    }
}
