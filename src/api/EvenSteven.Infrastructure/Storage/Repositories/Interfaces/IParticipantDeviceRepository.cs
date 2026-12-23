using EvenSteven.Shared.Models;

namespace EvenSteven.Infrastructure.Storage.Repositories.Interfaces
{
    public interface IParticipantDeviceRepository
    {
        Task<ParticipantDevice> AddAsync(Guid participantId, string deviceTokenHash, Guid roomId, CancellationToken cancellationToken = default);
        Task<ParticipantDevice?> GetByRoomAndDeviceHashAsync(Guid roomId, string deviceTokenHash, CancellationToken cancellationToken = default);
        Task<List<ParticipantDevice>> GetAllByParticipantIdAsync(Guid participantId, CancellationToken cancellationToken = default);
        Task<bool> HasDevicesAsync(Guid participantId, CancellationToken cancellationToken = default);
        Task DeleteByRoomAndDeviceHashAsync(Guid roomId, string deviceTokenHash, CancellationToken cancellationToken = default);
        Task DeleteByParticipantIdAsync(Guid participantId, CancellationToken cancellationToken = default);
    }
}
