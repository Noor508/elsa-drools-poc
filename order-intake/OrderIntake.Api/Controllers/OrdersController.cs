using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderIntake.Api.Requests;
using OrderIntake.Api.Responses;
using OrderIntake.Api.Services;

namespace OrderIntake.Api.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
public class OrdersController(IOrderService orderService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<OrderSummaryResponse>> Create(CreateOrderRequest req)
    {
        var result = await orderService.CreateAsync(req);
        return CreatedAtAction(nameof(GetById), new { id = result.PublicId }, result);
    }

    [HttpGet]
    public async Task<ActionResult<List<OrderSummaryResponse>>> GetAll(
        [FromQuery] string? status,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20) =>
        Ok(await orderService.GetAllAsync(status, search, page, pageSize));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderDetailResponse>> GetById(Guid id)
    {
        var order = await orderService.GetByIdAsync(id);
        if (order is null) return NotFound();
        return Ok(order);
    }

    [HttpPatch("{id:guid}")]
    public async Task<ActionResult<OrderSummaryResponse>> Update(Guid id, UpdateOrderRequest req)
    {
        var order = await orderService.UpdateAsync(id, req);
        if (order is null) return NotFound();
        return Ok(order);
    }

    [HttpPost("{id:guid}/parties")]
    public async Task<IActionResult> AddParty(Guid id, AddOrderPartyRequest req)
    {
        try
        {
            var result = await orderService.AddPartyAsync(id, req);
            if (!result) return NotFound("Order or party not found");
            return Ok();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ex.Message);
        }
    }

    [HttpDelete("{id:guid}/parties/{partyId:long}")]
    public async Task<IActionResult> RemoveParty(Guid id, long partyId)
    {
        var result = await orderService.RemovePartyAsync(id, partyId);
        if (!result) return NotFound();
        return NoContent();
    }

    [HttpPost("{id:guid}/properties")]
    public async Task<IActionResult> AddProperty(Guid id, CreatePropertyRequest req)
    {
        try { await orderService.AddPropertyAsync(id, req); return Ok(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpGet("{id:guid}/properties")]
    public async Task<ActionResult<List<OrderPropertyResponse>>> GetProperties(Guid id)
    {
        try { return Ok(await orderService.GetPropertiesAsync(id)); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpPost("{id:guid}/loans")]
    public async Task<IActionResult> AddLoan(Guid id, CreateLoanRequest req)
    {
        try { await orderService.AddLoanAsync(id, req); return Ok(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpGet("{id:guid}/loans")]
    public async Task<ActionResult<List<OrderLoanResponse>>> GetLoans(Guid id)
    {
        try { return Ok(await orderService.GetLoansAsync(id)); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpPost("intake")]
    public async Task<ActionResult<OrderSummaryResponse>> Intake(OrderIntakeRequest req)
    {
        var result = await orderService.IntakeAsync(req);
        return CreatedAtAction(nameof(GetById), new { id = result.PublicId }, result);
    }
}
