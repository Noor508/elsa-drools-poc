using OrderIntake.Api.Models;

namespace OrderIntake.Api.Requests;

public record CreateCommitmentRequest(
    string? CommitmentNumber,
    decimal? InsuredAmount,
    string? ProposedInsured,
    string? VestingAfterClosing,
    string? LegalDescription,
    string? Notes);

public record UpdateCommitmentRequest(
    CommitmentStatus Status,
    decimal? InsuredAmount,
    string? ProposedInsured,
    string? VestingAfterClosing,
    string? LegalDescription,
    string? IssuedBy,
    string? Notes);

public record AddScheduleBItemRequest(
    ScheduleBType Type,
    int ItemNumber,
    string Description,
    long? TitleFindingId);

public record UpdateScheduleBItemRequest(
    ScheduleBItemStatus Status,
    string? ResolutionNotes);
