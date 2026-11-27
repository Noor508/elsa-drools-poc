using OrderIntake.Api.Controllers;

namespace OrderIntake.Api.Services;

public interface ISigningService
{
    Task<List<SigningAppointmentSummary>> GetAppointmentsAsync(Guid orderId);
    Task<object> GetAppointmentAsync(Guid orderId, long appointmentId);
    Task<SigningAppointmentSummary> ScheduleAppointmentAsync(Guid orderId, ScheduleSigningRequest req);
    Task<object> SignDocumentAsync(Guid orderId, long appointmentId, long documentId, SignDocumentRequest req);
    Task<object> CompleteAppointmentAsync(Guid orderId, long appointmentId, CompleteSigningRequest req);
}
