using Microsoft.EntityFrameworkCore;
using OrderIntake.Api.Data;
using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public class ComplianceRepository(AppDbContext db) : IComplianceRepository
{
    public Task<List<ComplianceScreening>> GetByOrderAsync(long orderId) =>
        db.ComplianceScreenings.Include(s => s.Party).Where(s => s.OrderId == orderId).ToListAsync();

    public Task<bool> ExistsAsync(long orderId, long partyId, ScreeningType screeningType) =>
        db.ComplianceScreenings.AnyAsync(s => s.OrderId == orderId && s.PartyId == partyId && s.ScreeningType == screeningType);

    public Task<ComplianceScreening?> GetByIdAsync(long screeningId, long orderId) =>
        db.ComplianceScreenings.FirstOrDefaultAsync(s => s.Id == screeningId && s.OrderId == orderId);

    public Task<List<ComplianceScreening>> GetAllByOrderAsync(long orderId) =>
        db.ComplianceScreenings.Where(s => s.OrderId == orderId).ToListAsync();

    public async Task AddAsync(ComplianceScreening screening) => await db.ComplianceScreenings.AddAsync(screening);

    public Task SaveAsync() => db.SaveChangesAsync();
}
