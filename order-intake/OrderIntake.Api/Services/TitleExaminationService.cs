using OrderIntake.Api.Middleware;
using OrderIntake.Api.Models;
using OrderIntake.Api.Repositories;
using OrderIntake.Api.Requests;

namespace OrderIntake.Api.Services;

public class TitleExaminationService(ITitleExaminationRepository examRepo, IOrderRepository orderRepo) : ITitleExaminationService
{
    public async Task<object> GetAsync(Guid orderId)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException("Order not found");
        var exam = await examRepo.GetByOrderWithFindingsAsync(order.Id);
        if (exam is null) throw new NcsNotFoundException("No examination created yet");
        return ToResponse(exam);
    }

    public async Task<object> CreateAsync(Guid orderId, CreateExaminationRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException("Order not found");
        if (await examRepo.ExistsByOrderAsync(order.Id)) throw new NcsValidationException("Examination already exists for this order");

        var exam = new TitleExamination
        {
            OrderId = order.Id,
            ExaminerName = req.ExaminerName,
            VestingStatement = req.VestingStatement,
            ExaminationOpinion = req.ExaminationOpinion,
            Notes = req.Notes,
            Status = ExaminationStatus.InProgress
        };

        await examRepo.AddAsync(exam);
        orderRepo.AdvanceStatus(order, OrderStatus.ExaminationInProgress);
        order.UpdatedAtUtc = DateTime.UtcNow;
        await examRepo.SaveAsync();
        return ToResponse(exam);
    }

    public async Task<object> UpdateAsync(Guid orderId, UpdateExaminationRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException("Order not found");
        var exam = await examRepo.GetByOrderWithFindingsAsync(order.Id);
        if (exam is null) throw new NcsNotFoundException("No examination found");

        exam.Status = req.Status;
        if (req.VestingStatement is not null) exam.VestingStatement = req.VestingStatement;
        if (req.ExaminationOpinion is not null) exam.ExaminationOpinion = req.ExaminationOpinion;
        if (req.Notes is not null) exam.Notes = req.Notes;
        exam.UpdatedAtUtc = DateTime.UtcNow;

        if (req.Status == ExaminationStatus.Complete)
        {
            exam.ExaminedAtUtc = DateTime.UtcNow;
            orderRepo.AdvanceStatus(order, OrderStatus.ExaminationComplete);
        }

        order.UpdatedAtUtc = DateTime.UtcNow;
        await examRepo.SaveAsync();
        return ToResponse(exam);
    }

    public async Task<object> AddFindingAsync(Guid orderId, AddFindingRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException("Order not found");
        var exam = await examRepo.GetByOrderWithFindingsAsync(order.Id);
        if (exam is null) throw new NcsNotFoundException("No examination found — create examination first");

        var finding = new TitleFinding
        {
            ExaminationId = exam.Id,
            FindingType = req.FindingType,
            Priority = req.Priority,
            Description = req.Description,
            HolderName = req.HolderName,
            Amount = req.Amount,
            RecordedReference = req.RecordedReference,
            RecordedDate = req.RecordedDate,
            Status = FindingStatus.Open
        };

        await examRepo.AddFindingAsync(finding);
        exam.UpdatedAtUtc = DateTime.UtcNow;
        await examRepo.SaveAsync();
        return ToFindingResponse(finding);
    }

    public async Task<List<object>> GetFindingsAsync(Guid orderId)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException("Order not found");
        var exam = await examRepo.GetByOrderWithFindingsAsync(order.Id);
        if (exam is null) return [];
        return exam.Findings.Select(f => (object)ToFindingResponse(f)).ToList();
    }

    public async Task<object> UpdateFindingAsync(Guid orderId, long findingId, UpdateFindingRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException("Order not found");
        var exam = await examRepo.GetByOrderAsync(order.Id);
        if (exam is null) throw new NcsNotFoundException("No examination found");
        var finding = await examRepo.GetFindingAsync(findingId, exam.Id);
        if (finding is null) throw new NcsNotFoundException("Finding not found");

        finding.Status = req.Status;
        finding.ResolutionNotes = req.ResolutionNotes;
        finding.UpdatedAtUtc = DateTime.UtcNow;
        exam.UpdatedAtUtc = DateTime.UtcNow;
        await examRepo.SaveAsync();
        return ToFindingResponse(finding);
    }

    private static object ToResponse(TitleExamination x) => new
    {
        x.Id,
        Status = x.Status.ToString(),
        x.ExaminerName, x.VestingStatement, x.ExaminationOpinion, x.Notes,
        x.ExaminedAtUtc, x.CreatedAtUtc, x.UpdatedAtUtc,
        FindingCount = x.Findings.Count,
        OpenFindings = x.Findings.Count(f => f.Status == FindingStatus.Open),
        Findings = x.Findings.Select(ToFindingResponse)
    };

    private static object ToFindingResponse(TitleFinding f) => new
    {
        f.Id,
        FindingType = f.FindingType.ToString(),
        Priority = f.Priority.ToString(),
        Status = f.Status.ToString(),
        f.Description, f.HolderName, f.Amount, f.RecordedReference, f.RecordedDate,
        f.ResolutionNotes, f.CreatedAtUtc, f.UpdatedAtUtc
    };
}
