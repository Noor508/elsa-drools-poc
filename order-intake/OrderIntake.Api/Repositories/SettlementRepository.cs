using Microsoft.EntityFrameworkCore;
using OrderIntake.Api.Data;
using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public class SettlementRepository(AppDbContext db) : ISettlementRepository
{
    public Task<SettlementStatement?> GetByOrderAsync(long orderId) =>
        db.SettlementStatements.FirstOrDefaultAsync(s => s.OrderId == orderId);

    public async Task AddAsync(SettlementStatement statement) => await db.SettlementStatements.AddAsync(statement);

    public Task SaveAsync() => db.SaveChangesAsync();
}
