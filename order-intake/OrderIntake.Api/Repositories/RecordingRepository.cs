using Microsoft.EntityFrameworkCore;
using OrderIntake.Api.Data;
using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public class RecordingRepository(AppDbContext db) : IRecordingRepository
{
    public Task<List<RecordingOrder>> GetByOrderAsync(long orderId) =>
        db.RecordingOrders.Where(r => r.OrderId == orderId).OrderByDescending(r => r.CreatedAtUtc).ToListAsync();

    public Task<RecordingOrder?> GetLatestByOrderAsync(long orderId) =>
        db.RecordingOrders.OrderByDescending(r => r.CreatedAtUtc).FirstOrDefaultAsync(r => r.OrderId == orderId);

    public Task<RecordingOrder?> GetByIdAsync(long recordingId, long orderId) =>
        db.RecordingOrders.FirstOrDefaultAsync(r => r.Id == recordingId && r.OrderId == orderId);

    public async Task AddAsync(RecordingOrder recording) => await db.RecordingOrders.AddAsync(recording);

    public Task SaveAsync() => db.SaveChangesAsync();
}
