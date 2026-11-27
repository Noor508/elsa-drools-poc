using MassTransit;
using NCS.Contracts.Messaging;

namespace OrderIntake.Api.Consumers;

/// <summary>
/// Reacts to the OrderIntakeComplete domain event published by Elsa's PublishOrderIntakeCompleteActivity.
/// NCS API owns all customer-facing notifications — Elsa Server only orchestrates workflow steps
/// and publishes facts; it has no knowledge of email, templates, or customer data.
/// </summary>
public class OrderIntakeCompleteConsumer(
    ILogger<OrderIntakeCompleteConsumer> logger,
    IConfiguration configuration)
    : IConsumer<OrderIntakeCompleteMessage>
{
    public async Task Consume(ConsumeContext<OrderIntakeCompleteMessage> context)
    {
        var msg = context.Message;

        logger.LogInformation(
            "OrderIntakeComplete received — Order={OrderNumber} PublicId={PublicId} " +
            "Customer={CustomerName} ProductType={ProductType} RiskLevel={RiskLevel} Email={ContactEmail}",
            msg.OrderNumber, msg.PublicId, msg.CustomerName,
            msg.ProductType, msg.RiskLevel, msg.ContactEmail);

        await SendEmailAsync(msg, context.CancellationToken);
    }

    private async Task SendEmailAsync(OrderIntakeCompleteMessage msg, CancellationToken ct)
    {
        var smtpHost = configuration["Email:SmtpHost"];
        var fallbackToLog = configuration.GetValue("Email:FallbackToLogFile", true);

        var subject = $"NCS Order {msg.OrderNumber} — Intake Complete";
        var body = $"""
            Dear {msg.CustomerName},

            Your NCS TitleFlow order has been successfully submitted and is ready for processing.

            Order Summary
            ─────────────────────────────────────────
              Order Number  : {msg.OrderNumber}
              Reference ID  : {msg.PublicId}
              Product Type  : {msg.ProductType}
              Risk Level    : {msg.RiskLevel}
              Completed     : {msg.CompletedAt:yyyy-MM-dd HH:mm} UTC
            ─────────────────────────────────────────

            Your order will now proceed to compliance screening.
            You will receive updates as the title search progresses.

            Thank you,
            NCS TitleFlow Team
            Stewart National Commercial Services
            """;

        if (string.IsNullOrWhiteSpace(smtpHost) || fallbackToLog)
        {
            logger.LogInformation(
                """
                ════════════════════════════════════════════════════════
                EMAIL NOTIFICATION (simulated — configure Email:SmtpHost to send real email)
                To:      {ContactEmail}
                Subject: {Subject}
                ────────────────────────────────────────────────────────
                {Body}
                ════════════════════════════════════════════════════════
                """,
                msg.ContactEmail, subject, body);
            return;
        }

        try
        {
            var smtpPort = configuration.GetValue("Email:SmtpPort", 25);
            var fromAddress = configuration["Email:FromAddress"] ?? "noreply@ncs-titleflow.com";

            using var smtpClient = new System.Net.Mail.SmtpClient(smtpHost, smtpPort);
            using var email = new System.Net.Mail.MailMessage(fromAddress, msg.ContactEmail, subject, body);
            await smtpClient.SendMailAsync(email, ct);

            logger.LogInformation("Email sent to {ContactEmail} for order {OrderNumber}",
                msg.ContactEmail, msg.OrderNumber);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send email to {ContactEmail} for order {OrderNumber}; " +
                "configure Email:SmtpHost in appsettings.json to enable real email",
                msg.ContactEmail, msg.OrderNumber);
        }
    }
}
