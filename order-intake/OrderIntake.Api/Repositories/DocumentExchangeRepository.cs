using Microsoft.EntityFrameworkCore;
using OrderIntake.Api.Data;
using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public class DocumentExchangeRepository(AppDbContext db) : IDocumentExchangeRepository
{
    public Task<List<DocumentPackage>> GetByOrderAsync(long orderId) =>
        db.DocumentPackages.Include(p => p.Items).Where(p => p.OrderId == orderId)
            .OrderByDescending(p => p.CreatedAtUtc).ToListAsync();

    public Task<DocumentPackage?> GetByIdAsync(long packageId, long orderId) =>
        db.DocumentPackages.FirstOrDefaultAsync(p => p.Id == packageId && p.OrderId == orderId);

    public async Task AddAsync(DocumentPackage package) => await db.DocumentPackages.AddAsync(package);

    public Task SaveAsync() => db.SaveChangesAsync();
}
