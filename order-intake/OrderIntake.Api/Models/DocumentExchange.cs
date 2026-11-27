namespace OrderIntake.Api.Models;

/// <summary>
/// Stage 10 — Attorney / Client Document Exchange.
/// Tracks the distribution of Pro Forma, Commitment, Invoice, and UCC documents
/// to attorneys, clients, and lenders before signing.
/// </summary>
public class DocumentPackage
{
    public long Id { get; set; }
    public long OrderId { get; set; }

    /// <summary>Auto-generated package reference, e.g. PKG-20261105-ABC123.</summary>
    public string PackageNumber { get; set; } = string.Empty;

    public DocumentPackageStatus Status { get; set; } = DocumentPackageStatus.Pending;

    /// <summary>Type of package — PreClosing (commitment + proforma) or Closing (final docs).</summary>
    public DocumentPackageType PackageType { get; set; }

    public string? RecipientName { get; set; }
    public string? RecipientEmail { get; set; }

    /// <summary>Delivery method — Email, Portal, Physical, StewartConnect.</summary>
    public DeliveryMethod DeliveryMethod { get; set; } = DeliveryMethod.Email;

    public DateTime? SentAtUtc { get; set; }
    public DateTime? AcknowledgedAtUtc { get; set; }
    public string? Notes { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public Order Order { get; set; } = null!;
    public ICollection<DocumentPackageItem> Items { get; set; } = [];
}

/// <summary>Individual document within a package.</summary>
public class DocumentPackageItem
{
    public long Id { get; set; }
    public long DocumentPackageId { get; set; }

    public string DocumentType { get; set; } = string.Empty;  // Commitment, ProForma, Invoice, UCC
    public string DocumentName { get; set; } = string.Empty;
    public string? StoragePath { get; set; }
    public bool IsRequired { get; set; } = true;
    public bool IsIncluded { get; set; } = false;

    public DocumentPackage DocumentPackage { get; set; } = null!;
}
