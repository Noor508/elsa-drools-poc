using Microsoft.AspNetCore.Mvc;
using OrderIntake.Api.Requests;
using OrderIntake.Api.Services;

namespace OrderIntake.Api.Controllers;

[ApiController]
[Route("api/orders/{orderId:guid}/compliance-screenings")]
public class ComplianceScreeningController(IComplianceService complianceService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(Guid orderId) =>
        Ok(await complianceService.GetAllAsync(orderId));

    [HttpPost]
    public async Task<IActionResult> StartScreening(Guid orderId, StartScreeningRequest req) =>
        Ok(await complianceService.StartScreeningAsync(orderId, req));

    [HttpPatch("{screeningId:long}")]
    public async Task<IActionResult> UpdateResult(Guid orderId, long screeningId, UpdateScreeningRequest req) =>
        Ok(await complianceService.UpdateResultAsync(orderId, screeningId, req));
}
