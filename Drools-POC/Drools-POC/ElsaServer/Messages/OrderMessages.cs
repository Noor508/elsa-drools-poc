namespace ElsaServer.Messages;

/// <summary>
/// Published by the "Order Submission" workflow when an order request arrives over HTTP.
/// Consumed as the start trigger of the "Order Approval" workflow.
/// </summary>
public record OrderSubmitted(Guid OrderId, string Customer, decimal Total);

/// <summary>
/// Published by the "Order Approval" workflow when the order total is below the approval threshold.
/// </summary>
public record OrderApproved(Guid OrderId);

/// <summary>
/// Published by the "Order Approval" workflow when the order total meets or exceeds the approval threshold.
/// </summary>
public record OrderRejected(Guid OrderId, string Reason);
