namespace OrderIntake.Api.Models;

/// <summary>
/// Stage 11 — Signing &amp; Document Execution.
/// Manages signing appointments, document execution, and integration with
/// Remote Choice (Stewart's eSign / in-person signing platform).
/// </summary>
public class SigningAppointment
{
    public long Id { get; set; }
    public long OrderId { get; set; }

    public string AppointmentNumber { get; set; } = string.Empty;
    public SigningStatus Status { get; set; } = SigningStatus.Scheduled;

    /// <summary>InPerson (closing table), eSign (Remote Choice), Hybrid.</summary>
    public SigningMethod Method { get; set; }

    public DateTime? ScheduledAtUtc { get; set; }
    public string? Location { get; set; }

    /// <summary>
    /// Remote Choice session ID — used to track eSign sessions with Stewart's
    /// document signing platform. Null for in-person signings.
    /// </summary>
    public string? RemoteChoiceSessionId { get; set; }
    public string? RemoteChoiceStatus { get; set; }

    public DateTime? SignedAtUtc { get; set; }
    public string? NotaryName { get; set; }
    public string? NotaryCommissionNumber { get; set; }
    public string? Notes { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public Order Order { get; set; } = null!;
    public ICollection<SigningDocument> Documents { get; set; } = [];
}

/// <summary>Tracks each document that must be signed at the appointment.</summary>
public class SigningDocument
{
    public long Id { get; set; }
    public long SigningAppointmentId { get; set; }

    public string DocumentType { get; set; } = string.Empty;  // Deed, Note, SecurityInstrument, HUD-1
    public string DocumentName { get; set; } = string.Empty;
    public bool IsRequired { get; set; } = true;
    public bool IsSigned { get; set; } = false;
    public DateTime? SignedAtUtc { get; set; }
    public string? SignedByName { get; set; }

    public SigningAppointment SigningAppointment { get; set; } = null!;
}
