using Microsoft.EntityFrameworkCore;
using OrderIntake.Api.Data;
using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public class SigningRepository(AppDbContext db) : ISigningRepository
{
    public Task<List<SigningAppointment>> GetByOrderAsync(long orderId) =>
        db.SigningAppointments.Include(a => a.Documents).Where(a => a.OrderId == orderId)
            .OrderByDescending(a => a.CreatedAtUtc).ToListAsync();

    public Task<SigningAppointment?> GetByIdAsync(long appointmentId, long orderId) =>
        db.SigningAppointments.Include(a => a.Documents)
            .FirstOrDefaultAsync(a => a.Id == appointmentId && a.OrderId == orderId);

    public Task<SigningAppointment?> GetByIdWithOrderAsync(long appointmentId, Guid orderPublicId) =>
        db.SigningAppointments.Include(a => a.Documents).Include(a => a.Order)
            .FirstOrDefaultAsync(a => a.Id == appointmentId && a.Order.PublicId == orderPublicId);

    public async Task AddAsync(SigningAppointment appointment) => await db.SigningAppointments.AddAsync(appointment);

    public Task SaveAsync() => db.SaveChangesAsync();
}
