using OrderIntake.Api.Models;

namespace OrderIntake.Api.Requests;

public record StartScreeningRequest(ScreeningType ScreeningType, string? ScreenedBySystem = "Manual");

public record UpdateScreeningRequest(ScreeningStatus Status, string? ResultDetail, string? ReviewNotes, string? ReviewedBy);
