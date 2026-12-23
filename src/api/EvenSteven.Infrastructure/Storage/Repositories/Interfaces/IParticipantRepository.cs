using EvenSteven.Shared.Models;

namespace EvenSteven.Infrastructure.Storage.Repositories.Interfaces
{
    public interface IParticipantRepository
    {
        Task<Participant?> GetByIdAsync(Guid participantId, CancellationToken cancellationToken = default);
        Task<List<Participant>> GetAllByRoomIdAsync(Guid roomId, CancellationToken cancellationToken = default);
        Task<Participant?> GetByRoomAndDeviceHashAsync(Guid roomId, string deviceTokenHash, CancellationToken cancellationToken = default);
        Task<Participant> CreateAsync(Guid roomId, string name, ParticipantRole role = ParticipantRole.Member, CancellationToken cancellationToken = default);
        Task UpdateNameAsync(Guid participantId, string newName, CancellationToken cancellationToken = default);
        Task SetPairCodeAsync(Guid participantId, string pairCode, DateTimeOffset expiresAt, CancellationToken cancellationToken = default);
        Task<Participant?> ValidatePairCodeAsync(Guid roomId, string pairCode, DateTimeOffset nowUtc, CancellationToken cancellationToken = default);
        Task ClearPairCodeAsync(Guid participantId, CancellationToken cancellationToken = default);
        Task DeleteByIdAsync(Guid participantId, CancellationToken cancellationToken = default);
    }
}
