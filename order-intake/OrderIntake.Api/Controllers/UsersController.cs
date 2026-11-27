using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderIntake.Api.Services;

namespace OrderIntake.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = "Admin")]
[Tags("User Management")]
public class UsersController(IUserService userService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<UserSummary>>> GetAll() =>
        Ok(await userService.GetAllAsync());

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UserSummary>> GetById(Guid id) =>
        Ok(await userService.GetByIdAsync(id));

    [HttpPost]
    public async Task<ActionResult<UserSummary>> Create([FromBody] CreateUserRequest req)
    {
        var user = await userService.CreateAsync(req);
        return CreatedAtAction(nameof(GetById), new { id = user.PublicId }, user);
    }

    [HttpPatch("{id:guid}")]
    public async Task<ActionResult<UserSummary>> Update(Guid id, [FromBody] UpdateUserRequest req) =>
        Ok(await userService.UpdateAsync(id, req));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Deactivate(Guid id)
    {
        await userService.DeactivateAsync(id);
        return NoContent();
    }
}

public record CreateUserRequest(
    string Username,
    string Password,
    string FirstName,
    string LastName,
    string Email,
    string? Phone,
    string[] Roles,
    string? BranchCode);

public record UpdateUserRequest(
    string? FirstName,
    string? LastName,
    string? Phone,
    string[]? Roles,
    string? BranchCode);

public record UserSummary(
    Guid PublicId,
    string Username,
    string FirstName,
    string LastName,
    string Email,
    string[] Roles,
    string? BranchCode,
    bool IsActive,
    DateTime? LastLoginAt,
    DateTime CreatedAt);
