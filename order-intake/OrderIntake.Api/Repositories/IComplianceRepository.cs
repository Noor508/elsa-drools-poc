using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public interface IComplianceRepository
{
    Task<List<ComplianceScreening>> GetByOrderAsync(long orderId);
    Task<bool> ExistsAsync(long orderId, long partyId, ScreeningType screeningType);
    Task<ComplianceScreening?> GetByIdAsync(long screeningId, long orderId);
    Task AddAsync(ComplianceScreening screening);
    Task SaveAsync();
}
