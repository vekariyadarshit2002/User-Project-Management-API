using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectManagement.Application;
namespace ProjectManagement.Api.Controllers;

[ApiController, Route("api/users"), Authorize(Policy = "AdminOnly")]
public sealed class UsersController(IUserService users) : ControllerBase
{
    private int ActorId => int.Parse(User.FindFirstValue("sub")!);
    [HttpGet]
    public async Task<ActionResult<PageResult<UserDto>>> List([FromQuery] UserQuery query, CancellationToken ct) => Ok(await users.ListAsync(query, ct));
    [HttpGet("{id:int:min(1)}")]
    public async Task<ActionResult<UserDto>> Get(int id, CancellationToken ct) => Ok(await users.GetAsync(id, ct));
    [HttpPost]
    public async Task<ActionResult<UserDto>> Create(CreateUserRequest request, CancellationToken ct)
    {
        var user = await users.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = user.Id }, user);
    }
    [HttpPut("{id:int:min(1)}")]
    public async Task<ActionResult<UserDto>> Update(int id, UpdateUserRequest request, CancellationToken ct) => Ok(await users.UpdateAsync(id, ActorId, request, ct));
    [HttpDelete("{id:int:min(1)}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    { await users.DeleteAsync(id, ActorId, ct); return NoContent(); }
}
