using Microsoft.AspNetCore.Mvc;
using OrderIntake.Api.Requests;
using OrderIntake.Api.Services;

namespace OrderIntake.Api.Controllers;

[ApiController]
[Route("api/orders/{orderId:guid}/underwriting")]
public class UnderwritingController(IUnderwritingService underwritingService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(Guid orderId) =>
        Ok(await underwritingService.GetAsync(orderId));

    [HttpPost]
    public async Task<IActionResult> Create(Guid orderId, CreateUnderwritingReviewRequest req) =>
        Ok(await underwritingService.CreateAsync(orderId, req));

    [HttpPatch]
    public async Task<IActionResult> Update(Guid orderId, UpdateUnderwritingReviewRequest req) =>
        Ok(await underwritingService.UpdateAsync(orderId, req));

    [HttpPost("requirements")]
    public async Task<IActionResult> AddRequirement(Guid orderId, AddUnderwritingRequirementRequest req) =>
        Ok(await underwritingService.AddRequirementAsync(orderId, req));

    [HttpGet("requirements")]
    public async Task<IActionResult> GetRequirements(Guid orderId) =>
        Ok(await underwritingService.GetRequirementsAsync(orderId));

    [HttpPatch("requirements/{reqId:long}")]
    public async Task<IActionResult> UpdateRequirement(Guid orderId, long reqId, UpdateUnderwritingRequirementRequest payload) =>
        Ok(await underwritingService.UpdateRequirementAsync(orderId, reqId, payload));
}
