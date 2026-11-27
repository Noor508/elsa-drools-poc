using Microsoft.EntityFrameworkCore;
using OrderIntake.Api.Data;
using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public class ReconciliationRepository(AppDbContext db) : IReconciliationRepository
{
    public Task<FileReconciliation?> GetByOrderAsync(long orderId) =>
        db.FileReconciliations.FirstOrDefaultAsync(r => r.OrderId == orderId);

    public async Task AddAsync(FileReconciliation reconciliation) => await db.FileReconciliations.AddAsync(reconciliation);

    public Task SaveAsync() => db.SaveChangesAsync();
}
