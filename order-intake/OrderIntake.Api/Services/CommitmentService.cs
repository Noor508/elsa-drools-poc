using OrderIntake.Api.Middleware;
using OrderIntake.Api.Models;
using OrderIntake.Api.Repositories;
using OrderIntake.Api.Requests;

namespace OrderIntake.Api.Services;

public class CommitmentService(ICommitmentRepository commitmentRepo, IOrderRepository orderRepo) : ICommitmentService
{
    public async Task<object> GetAsync(Guid orderId)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException("Order not found");
        var commitment = await commitmentRepo.GetByOrderWithItemsAsync(order.Id);
        if (commitment is null) throw new NcsNotFoundException("No commitment created yet");
        return ToResponse(commitment);
    }

    public async Task<object> CreateAsync(Guid orderId, CreateCommitmentRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException("Order not found");
        if (await commitmentRepo.ExistsByOrderAsync(order.Id)) throw new NcsValidationException("Commitment already exists for this order");

        var commitment = new TitleCommitment
        {
            OrderId = order.Id,
            CommitmentNumber = req.CommitmentNumber ?? GenerateCommitmentNumber(),
            InsuredAmount = req.InsuredAmount,
            ProposedInsured = req.ProposedInsured,
            VestingAfterClosing = req.VestingAfterClosing,
            LegalDescription = req.LegalDescription,
            Notes = req.Notes,
            Status = CommitmentStatus.Draft
        };

        await commitmentRepo.AddAsync(commitment);
        orderRepo.AdvanceStatus(order, OrderStatus.CommitmentDraft);
        order.UpdatedAtUtc = DateTime.UtcNow;
        await commitmentRepo.SaveAsync();
        return ToResponse(commitment);
    }

    public async Task<object> UpdateAsync(Guid orderId, UpdateCommitmentRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException("Order not found");
        var commitment = await commitmentRepo.GetByOrderWithItemsAsync(order.Id);
        if (commitment is null) throw new NcsNotFoundException("No commitment found");

        commitment.Status = req.Status;
        if (req.InsuredAmount.HasValue) commitment.InsuredAmount = req.InsuredAmount;
        if (req.ProposedInsured is not null) commitment.ProposedInsured = req.ProposedInsured;
        if (req.VestingAfterClosing is not null) commitment.VestingAfterClosing = req.VestingAfterClosing;
        if (req.LegalDescription is not null) commitment.LegalDescription = req.LegalDescription;
        if (req.IssuedBy is not null) commitment.IssuedBy = req.IssuedBy;
        if (req.Notes is not null) commitment.Notes = req.Notes;
        commitment.UpdatedAtUtc = DateTime.UtcNow;

        if (req.Status == CommitmentStatus.Issued)
        {
            commitment.IssuedAtUtc = DateTime.UtcNow;
            orderRepo.AdvanceStatus(order, OrderStatus.CommitmentIssued);
        }

        order.UpdatedAtUtc = DateTime.UtcNow;
        await commitmentRepo.SaveAsync();
        return ToResponse(commitment);
    }

    public async Task<object> AddScheduleBItemAsync(Guid orderId, AddScheduleBItemRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException("Order not found");
        var commitment = await commitmentRepo.GetByOrderWithItemsAsync(order.Id);
        if (commitment is null) throw new NcsNotFoundException("Create commitment first");

        var item = new CommitmentScheduleBItem
        {
            CommitmentId = commitment.Id,
            Type = req.Type,
            ItemNumber = req.ItemNumber,
            Description = req.Description,
            TitleFindingId = req.TitleFindingId,
            Status = req.Type == ScheduleBType.Exception ? ScheduleBItemStatus.Exception : ScheduleBItemStatus.Open
        };

        await commitmentRepo.AddScheduleBItemAsync(item);
        commitment.UpdatedAtUtc = DateTime.UtcNow;
        await commitmentRepo.SaveAsync();
        return ToItemResponse(item);
    }

    public async Task<List<object>> GetScheduleBAsync(Guid orderId, ScheduleBType? type)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException("Order not found");
        var items = await commitmentRepo.GetScheduleBItemsAsync(order.Id, type);
        return items.Select(i => (object)ToItemResponse(i)).ToList();
    }

    public async Task<object> UpdateScheduleBItemAsync(Guid orderId, long itemId, UpdateScheduleBItemRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException("Order not found");
        var commitment = await commitmentRepo.GetByOrderAsync(order.Id);
        if (commitment is null) throw new NcsNotFoundException("No commitment found");
        var item = await commitmentRepo.GetScheduleBItemAsync(itemId, commitment.Id);
        if (item is null) throw new NcsNotFoundException("Schedule B item not found");

        item.Status = req.Status;
        item.ResolutionNotes = req.ResolutionNotes;
        item.UpdatedAtUtc = DateTime.UtcNow;
        if (req.Status == ScheduleBItemStatus.Cleared) item.ClearedAtUtc = DateTime.UtcNow;
        commitment.UpdatedAtUtc = DateTime.UtcNow;
        await commitmentRepo.SaveAsync();
        return ToItemResponse(item);
    }

    private static string GenerateCommitmentNumber() =>
        $"CMT-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}";

    private static object ToResponse(TitleCommitment c) => new
    {
        c.Id, c.CommitmentNumber,
        Status = c.Status.ToString(),
        c.EffectiveDate, c.InsuredAmount, c.ProposedInsured, c.VestingAfterClosing,
        c.LegalDescription, c.IssuedBy, c.IssuedAtUtc, c.Notes, c.CreatedAtUtc, c.UpdatedAtUtc,
        RequirementCount = c.ScheduleBItems.Count(i => i.Type == ScheduleBType.Requirement),
        ExceptionCount = c.ScheduleBItems.Count(i => i.Type == ScheduleBType.Exception),
        OpenRequirements = c.ScheduleBItems.Count(i => i.Type == ScheduleBType.Requirement && i.Status == ScheduleBItemStatus.Open),
        ScheduleBI = c.ScheduleBItems.Where(i => i.Type == ScheduleBType.Requirement).OrderBy(i => i.ItemNumber).Select(ToItemResponse),
        ScheduleBII = c.ScheduleBItems.Where(i => i.Type == ScheduleBType.Exception).OrderBy(i => i.ItemNumber).Select(ToItemResponse)
    };

    private static object ToItemResponse(CommitmentScheduleBItem i) => new
    {
        i.Id, Type = i.Type.ToString(), i.ItemNumber,
        Status = i.Status.ToString(), i.Description, i.TitleFindingId, i.ResolutionNotes, i.ClearedAtUtc
    };
}
