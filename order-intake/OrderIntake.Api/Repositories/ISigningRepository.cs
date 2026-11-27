using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public interface ISigningRepository
{
    Task<List<SigningAppointment>> GetByOrderAsync(long orderId);
    Task<SigningAppointment?> GetByIdAsync(long appointmentId, long orderId);
    Task<SigningAppointment?> GetByIdWithOrderAsync(long appointmentId, Guid orderPublicId);
    Task AddAsync(SigningAppointment appointment);
    Task SaveAsync();
}
