using Microsoft.AspNetCore.Mvc;
using OrderIntake.Api.Models;
using OrderIntake.Api.Requests;
using OrderIntake.Api.Services;

namespace OrderIntake.Api.Controllers;

[ApiController]
[Route("api/orders/{orderId:guid}/commitment")]
public class TitleCommitmentController(ICommitmentService commitmentService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(Guid orderId) =>
        Ok(await commitmentService.GetAsync(orderId));

    [HttpPost]
    public async Task<IActionResult> Create(Guid orderId, CreateCommitmentRequest req) =>
        Ok(await commitmentService.CreateAsync(orderId, req));

    [HttpPatch]
    public async Task<IActionResult> Update(Guid orderId, UpdateCommitmentRequest req) =>
        Ok(await commitmentService.UpdateAsync(orderId, req));

    [HttpPost("schedule-b")]
    public async Task<IActionResult> AddScheduleBItem(Guid orderId, AddScheduleBItemRequest req) =>
        Ok(await commitmentService.AddScheduleBItemAsync(orderId, req));

    [HttpGet("schedule-b")]
    public async Task<IActionResult> GetScheduleB(Guid orderId, [FromQuery] ScheduleBType? type = null) =>
        Ok(await commitmentService.GetScheduleBAsync(orderId, type));

    [HttpPatch("schedule-b/{itemId:long}")]
    public async Task<IActionResult> UpdateScheduleBItem(Guid orderId, long itemId, UpdateScheduleBItemRequest req) =>
        Ok(await commitmentService.UpdateScheduleBItemAsync(orderId, itemId, req));
}
