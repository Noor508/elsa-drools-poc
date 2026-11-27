namespace NCS.Contracts.Messaging;

/// <summary>
/// Published by Elsa's PublishOrderIntakeCompleteActivity when NCS Order Intake (stages 1–3) is complete.
/// Consumed by NCS API to send email notification and trigger downstream processing.
/// Kept in a shared contracts library so neither side imports the other's assemblies.
/// </summary>
public record OrderIntakeCompleteMessage(
    string OrderId,
    string OrderNumber,
    string PublicId,
    string ProductType,
    string RiskLevel,
    string CustomerName,
    string ContactEmail,
    DateTime CompletedAt);
