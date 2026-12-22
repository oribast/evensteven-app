using EvenSteven.Shared.Models;

namespace EvenSteven.Infrastructure.Storage.Repositories.Interfaces
{
    public interface IParticipantRepository
    {
        Task<Participant?> GetParticipantByIdAsync(Guid participantId, CancellationToken cancellationToken = default);
        Task<List<Participant>> GetParticipantsByRoomIdAsync(Guid roomId, CancellationToken cancellationToken = default);
        Task<Participant?> GetParticipantByRoomAndDeviceHashAsync(Guid roomId, string deviceTokenHash, CancellationToken cancellationToken = default);
        Task<Participant> CreateParticipantAsync(Guid roomId, string name, ParticipantRole role = ParticipantRole.Member, CancellationToken cancellationToken = default);
        Task UpdateParticipantNameAsync(Guid participantId, string newName, CancellationToken cancellationToken = default);
        Task SetPairCodeAsync(Guid participantId, string pairCode, DateTimeOffset expiresAt, CancellationToken cancellationToken = default);
        Task<Participant?> ValidatePairCodeAsync(Guid roomId, Guid participantId, string pairCode, DateTimeOffset nowUtc, CancellationToken cancellationToken = default);
        Task ClearPairCodeAsync(Guid participantId, CancellationToken cancellationToken = default);
        Task DeleteParticipantByIdAsync(Guid participantId, CancellationToken cancellationToken = default);
    }
}
