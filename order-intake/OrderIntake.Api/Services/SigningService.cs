using OrderIntake.Api.Controllers;
using OrderIntake.Api.Middleware;
using OrderIntake.Api.Models;
using OrderIntake.Api.Repositories;

namespace OrderIntake.Api.Services;

public class SigningService(ISigningRepository signingRepo, IOrderRepository orderRepo, ILogger<SigningService> logger) : ISigningService
{
    public async Task<List<SigningAppointmentSummary>> GetAppointmentsAsync(Guid orderId)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");
        var appointments = await signingRepo.GetByOrderAsync(order.Id);
        return appointments.Select(ToSummary).ToList();
    }

    public async Task<object> GetAppointmentAsync(Guid orderId, long appointmentId)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");
        var appt = await signingRepo.GetByIdAsync(appointmentId, order.Id);
        if (appt is null) throw new NcsNotFoundException("Appointment not found");

        return new
        {
            id = appt.Id,
            appointmentNumber = appt.AppointmentNumber,
            status = appt.Status.ToString(),
            method = appt.Method.ToString(),
            scheduledAtUtc = appt.ScheduledAtUtc,
            location = appt.Location,
            notaryName = appt.NotaryName,
            documents = appt.Documents.Select(d => new
            {
                id = d.Id,
                documentType = d.DocumentType,
                documentName = d.DocumentName,
                isRequired = d.IsRequired,
                isSigned = d.IsSigned,
                signedAtUtc = d.SignedAtUtc
            })
        };
    }

    public async Task<SigningAppointmentSummary> ScheduleAppointmentAsync(Guid orderId, ScheduleSigningRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");

        var appointment = new SigningAppointment
        {
            OrderId = order.Id,
            AppointmentNumber = GenerateAppointmentNumber(),
            Status = SigningStatus.Scheduled,
            Method = req.Method,
            ScheduledAtUtc = req.ScheduledAtUtc,
            Location = req.Location,
            Notes = req.Notes
        };

        var standardDocs = GetStandardDocuments(req.Method);
        foreach (var doc in standardDocs)
            appointment.Documents.Add(doc);

        await signingRepo.AddAsync(appointment);
        orderRepo.AdvanceStatus(order, OrderStatus.SigningScheduled);
        await signingRepo.SaveAsync();

        logger.LogInformation("Signing appointment {ApptNumber} scheduled for order {OrderNumber}. Method: {Method}",
            appointment.AppointmentNumber, order.OrderNumber, req.Method);

        return ToSummary(appointment);
    }

    public async Task<object> SignDocumentAsync(Guid orderId, long appointmentId, long documentId, SignDocumentRequest req)
    {
        var appt = await signingRepo.GetByIdWithOrderAsync(appointmentId, orderId);
        if (appt is null) throw new NcsNotFoundException("Appointment not found");

        var doc = appt.Documents.FirstOrDefault(d => d.Id == documentId);
        if (doc is null) throw new NcsNotFoundException("Document not found in this appointment");

        doc.IsSigned = true;
        doc.SignedAtUtc = DateTime.UtcNow;
        doc.SignedByName = req.SignedByName;
        appt.UpdatedAtUtc = DateTime.UtcNow;
        await signingRepo.SaveAsync();

        return new { message = $"{doc.DocumentName} signed by {req.SignedByName}" };
    }

    public async Task<object> CompleteAppointmentAsync(Guid orderId, long appointmentId, CompleteSigningRequest req)
    {
        var appt = await signingRepo.GetByIdWithOrderAsync(appointmentId, orderId);
        if (appt is null) throw new NcsNotFoundException("Appointment not found");

        var unsignedRequired = appt.Documents.Where(d => d.IsRequired && !d.IsSigned).ToList();
        if (unsignedRequired.Count > 0)
            throw new NcsBusinessRuleException("RULE-SIGN-GATE",
                $"Cannot complete signing: {unsignedRequired.Count} required document(s) are not signed: " +
                string.Join(", ", unsignedRequired.Select(d => d.DocumentName)));

        appt.Status = SigningStatus.Completed;
        appt.SignedAtUtc = DateTime.UtcNow;
        appt.NotaryName = req.NotaryName;
        appt.NotaryCommissionNumber = req.NotaryCommissionNumber;
        appt.UpdatedAtUtc = DateTime.UtcNow;

        orderRepo.AdvanceStatus(appt.Order, OrderStatus.SigningComplete);
        await signingRepo.SaveAsync();

        logger.LogInformation("Signing completed for order {OrderNumber}", appt.Order.OrderNumber);
        return new { message = "Signing appointment completed", completedAt = appt.SignedAtUtc };
    }

    private static string GenerateAppointmentNumber() =>
        $"SGN-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..6].ToUpper()}";

    private static List<SigningDocument> GetStandardDocuments(SigningMethod method)
    {
        var docs = new List<SigningDocument>
        {
            new() { DocumentType = "Deed", DocumentName = "Warranty Deed / Grant Deed", IsRequired = true },
            new() { DocumentType = "Note", DocumentName = "Promissory Note", IsRequired = true },
            new() { DocumentType = "Mortgage", DocumentName = "Deed of Trust / Mortgage", IsRequired = true },
            new() { DocumentType = "SettlementStatement", DocumentName = "ALTA Settlement Statement", IsRequired = true },
            new() { DocumentType = "Affidavit", DocumentName = "Title Affidavit", IsRequired = true }
        };
        if (method == SigningMethod.InPerson)
            docs.Add(new SigningDocument { DocumentType = "NotaryAcknowledgment", DocumentName = "Notary Acknowledgment", IsRequired = true });
        return docs;
    }

    private static SigningAppointmentSummary ToSummary(SigningAppointment a) =>
        new(a.Id, a.AppointmentNumber, a.Status.ToString(), a.Method.ToString(),
            a.ScheduledAtUtc, a.SignedAtUtc, a.Location,
            a.Documents.Count, a.Documents.Count(d => d.IsSigned),
            a.Documents.Count(d => d.IsRequired && !d.IsSigned),
            a.CreatedAtUtc);
}
