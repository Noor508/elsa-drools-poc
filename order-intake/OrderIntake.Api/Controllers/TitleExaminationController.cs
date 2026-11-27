using Microsoft.AspNetCore.Mvc;
using OrderIntake.Api.Requests;
using OrderIntake.Api.Services;

namespace OrderIntake.Api.Controllers;

[ApiController]
[Route("api/orders/{orderId:guid}/examination")]
public class TitleExaminationController(ITitleExaminationService titleExaminationService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(Guid orderId) =>
        Ok(await titleExaminationService.GetAsync(orderId));

    [HttpPost]
    public async Task<IActionResult> Create(Guid orderId, CreateExaminationRequest req) =>
        Ok(await titleExaminationService.CreateAsync(orderId, req));

    [HttpPatch]
    public async Task<IActionResult> Update(Guid orderId, UpdateExaminationRequest req) =>
        Ok(await titleExaminationService.UpdateAsync(orderId, req));

    [HttpPost("findings")]
    public async Task<IActionResult> AddFinding(Guid orderId, AddFindingRequest req) =>
        Ok(await titleExaminationService.AddFindingAsync(orderId, req));

    [HttpGet("findings")]
    public async Task<IActionResult> GetFindings(Guid orderId) =>
        Ok(await titleExaminationService.GetFindingsAsync(orderId));

    [HttpPatch("findings/{findingId:long}")]
    public async Task<IActionResult> UpdateFinding(Guid orderId, long findingId, UpdateFindingRequest req) =>
        Ok(await titleExaminationService.UpdateFindingAsync(orderId, findingId, req));
}
