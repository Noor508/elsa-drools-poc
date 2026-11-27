using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderIntake.Api.Models;
using OrderIntake.Api.Services;

namespace OrderIntake.Api.Controllers;

[ApiController]
[Route("api/orders/{orderId:guid}/signing")]
[Authorize]
[Tags("Stage 11 — Signing")]
public class SigningController(ISigningService signingService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<SigningAppointmentSummary>>> GetAppointments(Guid orderId) =>
        Ok(await signingService.GetAppointmentsAsync(orderId));

    [HttpGet("{appointmentId:long}")]
    public async Task<IActionResult> GetAppointment(Guid orderId, long appointmentId) =>
        Ok(await signingService.GetAppointmentAsync(orderId, appointmentId));

    [HttpPost]
    [Authorize(Roles = "Admin,TitleOfficer,Closer,Manager")]
    public async Task<ActionResult<SigningAppointmentSummary>> ScheduleAppointment(
        Guid orderId, [FromBody] ScheduleSigningRequest req)
    {
        var appt = await signingService.ScheduleAppointmentAsync(orderId, req);
        return CreatedAtAction(nameof(GetAppointments), new { orderId }, appt);
    }

    [HttpPost("{appointmentId:long}/documents/{documentId:long}/sign")]
    [Authorize(Roles = "Admin,TitleOfficer,Closer,Manager")]
    public async Task<IActionResult> SignDocument(Guid orderId, long appointmentId, long documentId,
        [FromBody] SignDocumentRequest req) =>
        Ok(await signingService.SignDocumentAsync(orderId, appointmentId, documentId, req));

    [HttpPost("{appointmentId:long}/complete")]
    [Authorize(Roles = "Admin,TitleOfficer,Closer,Manager")]
    public async Task<IActionResult> CompleteAppointment(Guid orderId, long appointmentId,
        [FromBody] CompleteSigningRequest req) =>
        Ok(await signingService.CompleteAppointmentAsync(orderId, appointmentId, req));
}

public record ScheduleSigningRequest(
    SigningMethod Method,
    DateTime? ScheduledAtUtc,
    string? Location,
    string? Notes);

public record SignDocumentRequest(string SignedByName);

public record CompleteSigningRequest(
    string? NotaryName,
    string? NotaryCommissionNumber);

public record SigningAppointmentSummary(
    long Id, string AppointmentNumber, string Status, string Method,
    DateTime? ScheduledAt, DateTime? SignedAt, string? Location,
    int TotalDocuments, int SignedDocuments, int PendingRequiredDocuments,
    DateTime CreatedAt);
