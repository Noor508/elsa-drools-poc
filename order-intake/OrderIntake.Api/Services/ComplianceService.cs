using OrderIntake.Api.Middleware;
using OrderIntake.Api.Models;
using OrderIntake.Api.Repositories;
using OrderIntake.Api.Requests;

namespace OrderIntake.Api.Services;

public class ComplianceService(IComplianceRepository complianceRepo, IOrderRepository orderRepo) : IComplianceService
{
    public async Task<List<object>> GetAllAsync(Guid orderId)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException("Order not found");
        var screenings = await complianceRepo.GetByOrderAsync(order.Id);
        return screenings.Select(s => (object)ToResponse(s)).ToList();
    }

    public async Task<object> StartScreeningAsync(Guid orderId, StartScreeningRequest req)
    {
        var order = await orderRepo.FindWithPartiesAsync(orderId);
        if (order is null) throw new NcsNotFoundException("Order not found");

        var activeParties = order.OrderParties.Where(op => op.IsActive).ToList();
        if (!activeParties.Any()) throw new NcsValidationException("No parties on this order to screen");

        var created = new List<object>();
        foreach (var op in activeParties)
        {
            var alreadyExists = await complianceRepo.ExistsAsync(order.Id, op.PartyId, req.ScreeningType);
            if (alreadyExists) continue;

            var screening = new ComplianceScreening
            {
                OrderId = order.Id,
                PartyId = op.PartyId,
                ScreeningType = req.ScreeningType,
                Status = ScreeningStatus.Pending,
                ScreenedBySystem = req.ScreenedBySystem,
                ScreenedAtUtc = DateTime.UtcNow
            };
            await complianceRepo.AddAsync(screening);
            created.Add(new { partyName = op.Party.PartyName, screeningType = req.ScreeningType.ToString() });
        }

        orderRepo.AdvanceStatus(order, OrderStatus.ScreeningInProgress);
        await complianceRepo.SaveAsync();
        return new { message = $"Screening initiated for {created.Count} parties", screenings = created };
    }

    public async Task<object> UpdateResultAsync(Guid orderId, long screeningId, UpdateScreeningRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException("Order not found");

        var screening = await complianceRepo.GetByIdAsync(screeningId, order.Id);
        if (screening is null) throw new NcsNotFoundException("Screening not found");

        screening.Status = req.Status;
        screening.ResultDetail = req.ResultDetail;
        screening.ReviewNotes = req.ReviewNotes;
        screening.ReviewedBy = req.ReviewedBy;
        screening.ReviewedAtUtc = DateTime.UtcNow;

        var allScreenings = await complianceRepo.GetByOrderAsync(order.Id);
        allScreenings[allScreenings.FindIndex(s => s.Id == screeningId)] = screening;

        var allDone = allScreenings.All(s =>
            s.Status == ScreeningStatus.Passed ||
            s.Status == ScreeningStatus.Failed ||
            s.Status == ScreeningStatus.ManualReview);

        if (allDone && order.Status == OrderStatus.ScreeningInProgress)
            orderRepo.AdvanceStatus(order, OrderStatus.ScreeningComplete);

        order.UpdatedAtUtc = DateTime.UtcNow;
        await complianceRepo.SaveAsync();
        return ToResponse(screening);
    }

    private static object ToResponse(ComplianceScreening s) => new
    {
        s.Id,
        s.PartyId,
        PartyName = s.Party?.PartyName,
        ScreeningType = s.ScreeningType.ToString(),
        Status = s.Status.ToString(),
        s.ResultDetail,
        s.ReviewNotes,
        s.ReviewedBy,
        s.ScreenedBySystem,
        s.ScreenedAtUtc,
        s.ReviewedAtUtc
    };
}
