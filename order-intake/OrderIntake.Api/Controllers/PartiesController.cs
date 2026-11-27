using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderIntake.Api.Requests;
using OrderIntake.Api.Responses;
using OrderIntake.Api.Services;

namespace OrderIntake.Api.Controllers;

[ApiController]
[Route("api/parties")]
[Authorize]
public class PartiesController(IPartyService partyService) : ControllerBase
{
    [HttpGet]
    
    public async Task<ActionResult<List<PartyResponse>>> GetAll([FromQuery] string? search) =>
        Ok(await partyService.GetAllAsync(search));

    [HttpPost]
    [Authorize(Roles = "Admin,TitleOfficer,Closer,Manager")]
    public async Task<ActionResult<PartyResponse>> Create(CreatePartyRequest req)
    {
        var party = await partyService.CreateAsync(req);
        return CreatedAtAction(nameof(GetById), new { id = party.PublicId }, party);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Admin,TitleOfficer,Closer,Manager")]
    public async Task<ActionResult<PartyResponse>> GetById(Guid id) =>
        Ok(await partyService.GetByIdAsync(id));
}
