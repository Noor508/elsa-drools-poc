using OrderIntake.Api.Models;

namespace OrderIntake.Api.Requests;

public record CreateExaminationRequest(string? ExaminerName, string? VestingStatement, string? ExaminationOpinion, string? Notes);

public record UpdateExaminationRequest(ExaminationStatus Status, string? VestingStatement, string? ExaminationOpinion, string? Notes);

public record AddFindingRequest(
    FindingType FindingType,
    FindingPriority Priority,
    string Description,
    string? HolderName,
    decimal? Amount,
    string? RecordedReference,
    DateOnly? RecordedDate);

public record UpdateFindingRequest(FindingStatus Status, string? ResolutionNotes);
