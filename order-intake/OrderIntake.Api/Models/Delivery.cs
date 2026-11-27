namespace OrderIntake.Api.Models;

/// <summary>
/// Stage 17 — Final Delivery.
/// Tracks the delivery of the final document package (policies, executed docs,
/// recorded instruments) to buyers, lenders, and attorneys.
///
/// Delivery methods: Electronic (NCS portal), FedEx, UPS, Courier.
/// Integration: FedEx and UPS APIs for physical shipment tracking.
/// </summary>
public class DeliveryOrder
{
    public long Id { get; set; }
    public long OrderId { get; set; }

    public string DeliveryOrderNumber { get; set; } = string.Empty;
    public DeliveryStatus Status { get; set; } = DeliveryStatus.Pending;

    // ── Recipient ─────────────────────────────────────────────────────────
    public string RecipientName { get; set; } = string.Empty;
    public string RecipientType { get; set; } = string.Empty;  // Buyer, Lender, Attorney
    public string? RecipientEmail { get; set; }
    public string? RecipientPhone { get; set; }

    // ── Delivery address ──────────────────────────────────────────────────
    public string? AddressLine1 { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? ZipCode { get; set; }

    // ── Method ────────────────────────────────────────────────────────────
    public DeliveryMethod DeliveryMethod { get; set; }

    // ── Physical shipment (FedEx/UPS) ─────────────────────────────────────
    public string? Carrier { get; set; }  // FedEx, UPS, Courier, Electronic
    public string? TrackingNumber { get; set; }

    /// <summary>Carrier service level, e.g. FedEx Overnight, UPS Ground.</summary>
    public string? ServiceLevel { get; set; }

    public DateTime? ShippedAtUtc { get; set; }
    public DateTime? DeliveredAtUtc { get; set; }
    public string? DeliveryConfirmation { get; set; }

    // ── Electronic delivery ───────────────────────────────────────────────
    public string? ElectronicPackageUrl { get; set; }
    public DateTime? EmailSentAtUtc { get; set; }
    public DateTime? PortalAccessedAtUtc { get; set; }

    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public Order Order { get; set; } = null!;
    public ICollection<DeliveryItem> Items { get; set; } = [];
}

/// <summary>Individual document included in a delivery.</summary>
public class DeliveryItem
{
    public long Id { get; set; }
    public long DeliveryOrderId { get; set; }

    public string DocumentType { get; set; } = string.Empty;
    public string DocumentName { get; set; } = string.Empty;
    public bool IsIncluded { get; set; } = true;

    public DeliveryOrder DeliveryOrder { get; set; } = null!;
}
