using EvenSteven.Shared.Models;

namespace EvenSteven.Infrastructure.Storage.Repositories.Interfaces
{
    public interface IParticipantDeviceRepository
    {
        Task<ParticipantDevice> AddAsync(Guid participantId, string deviceTokenHash, Guid roomId);
        Task<ParticipantDevice?> GetByRoomAndDeviceHashAsync(Guid roomId, string deviceTokenHash);
        Task<List<ParticipantDevice>> GetByParticipantIdAsync(Guid participantId);
        Task<bool> HasDevicesAsync(Guid participantId);
        Task DeleteByRoomAndDeviceHashAsync(Guid roomId, string deviceTokenHash);
        Task DeleteByParticipantIdAsync(Guid participantId);
    }
}
