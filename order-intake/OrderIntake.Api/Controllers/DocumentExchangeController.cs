using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderIntake.Api.Models;
using OrderIntake.Api.Services;

namespace OrderIntake.Api.Controllers;

[ApiController]
[Route("api/orders/{orderId:guid}/document-exchange")]
[Authorize]
[Tags("Stage 10 — Document Exchange")]
public class DocumentExchangeController(IDocumentExchangeService docExchangeService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<DocumentPackageSummary>>> GetPackages(Guid orderId) =>
        Ok(await docExchangeService.GetPackagesAsync(orderId));

    [HttpPost]
    [Authorize(Roles = "Admin,TitleOfficer,Closer,Manager")]
    public async Task<ActionResult<DocumentPackageSummary>> CreatePackage(Guid orderId, [FromBody] CreateDocumentPackageRequest req)
    {
        var pkg = await docExchangeService.CreatePackageAsync(orderId, req);
        return CreatedAtAction(nameof(GetPackages), new { orderId }, pkg);
    }

    [HttpPost("{packageId:long}/send")]
    [Authorize(Roles = "Admin,TitleOfficer,Closer,Manager")]
    public async Task<IActionResult> SendPackage(Guid orderId, long packageId) =>
        Ok(await docExchangeService.SendPackageAsync(orderId, packageId));

    [HttpPost("{packageId:long}/acknowledge")]
    public async Task<IActionResult> Acknowledge(Guid orderId, long packageId) =>
        Ok(await docExchangeService.AcknowledgeAsync(orderId, packageId));
}

public record CreateDocumentPackageRequest(
    DocumentPackageType PackageType,
    string RecipientName,
    string? RecipientEmail,
    DeliveryMethod DeliveryMethod,
    List<string> DocumentTypes,
    string? Notes);

public record DocumentPackageItemSummary(string DocumentType, string DocumentName, bool IsRequired, bool IsIncluded);

public record DocumentPackageSummary(
    long Id, string PackageNumber, string Status, string PackageType,
    string? RecipientName, string? RecipientEmail, string DeliveryMethod,
    DateTime? SentAt, DateTime? AcknowledgedAt,
    List<DocumentPackageItemSummary> Items,
    DateTime CreatedAt);
