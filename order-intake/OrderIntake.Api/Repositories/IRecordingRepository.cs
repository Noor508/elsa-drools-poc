using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public interface IRecordingRepository
{
    Task<List<RecordingOrder>> GetByOrderAsync(long orderId);
    Task<RecordingOrder?> GetLatestByOrderAsync(long orderId);
    Task<RecordingOrder?> GetByIdAsync(long recordingId, long orderId);
    Task AddAsync(RecordingOrder recording);
    Task SaveAsync();
}
