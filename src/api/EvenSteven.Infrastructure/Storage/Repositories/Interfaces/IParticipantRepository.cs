using EvenSteven.Shared.Models;

namespace EvenSteven.Infrastructure.Storage.Repositories.Interfaces
{
    public interface IParticipantRepository
    {
        Task<Participant?> GetParticipantByIdAsync(Guid participantId);
        Task<List<Participant>> GetParticipantsByRoomIdAsync(Guid roomId);
        Task<Participant?> GetParticipantByRoomAndDeviceHashAsync(Guid roomId, string deviceTokenHash);
        Task<Participant> CreateParticipantAsync(Guid roomId, string name, ParticipantRole role = ParticipantRole.Member);
        Task UpdateParticipantNameAsync(Guid participantId, string newName);
        Task SetPairCodeAsync(Guid participantId, string pairCode, DateTimeOffset expiresAt);
        Task<Participant?> ValidatePairCodeAsync(Guid roomId, Guid participantId, string pairCode, DateTimeOffset nowUtc);
        Task ClearPairCodeAsync(Guid participantId);
        Task DeleteParticipantByIdAsync(Guid participantId);
    }
}
