using OrderIntake.Api.Models;

namespace OrderIntake.Api.Requests;

public record CreateUnderwritingReviewRequest(
    string? UnderwriterName,
    string? RiskSummary,
    bool LiabilityAboveThreshold = false,
    decimal? LiabilityAmount = null);

public record UpdateUnderwritingReviewRequest(
    UnderwritingStatus Status,
    string? RiskSummary,
    string? ApprovalNotes);

public record AddUnderwritingRequirementRequest(
    string Description,
    string? AssignedTo,
    DateTime? DueDate);

public record UpdateUnderwritingRequirementRequest(
    UnderwritingRequirementStatus Status,
    string? ResolutionNotes);
