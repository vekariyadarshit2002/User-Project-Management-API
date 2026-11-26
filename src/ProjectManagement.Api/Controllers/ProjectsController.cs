using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectManagement.Application;
namespace ProjectManagement.Api.Controllers;

[ApiController, Route("api/projects"), Authorize(Policy = "ProjectRead")]
public sealed class ProjectsController(IProjectService projects) : ControllerBase
{
    private int? VisibleTo => User.IsInRole("Admin") ? null : int.Parse(User.FindFirstValue("sub")!);
    [HttpGet]
    public async Task<ActionResult<PageResult<ProjectDto>>> List([FromQuery] ProjectQuery query, CancellationToken ct) => Ok(await projects.ListAsync(query, VisibleTo, ct));
    [HttpGet("{id:int:min(1)}")]
    public async Task<ActionResult<ProjectDto>> Get(int id, CancellationToken ct) => Ok(await projects.GetAsync(id, VisibleTo, ct));
    [HttpPost, Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<ProjectDto>> Create(SaveProjectRequest request, CancellationToken ct)
    { var project = await projects.CreateAsync(request, ct); return CreatedAtAction(nameof(Get), new { id = project.Id }, project); }
    [HttpPut("{id:int:min(1)}"), Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<ProjectDto>> Update(int id, SaveProjectRequest request, CancellationToken ct) => Ok(await projects.UpdateAsync(id, request, ct));
    [HttpPut("{id:int:min(1)}/users/{userId:int:min(1)}"), Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Assign(int id, int userId, CancellationToken ct)
    { await projects.AssignAsync(id, userId, ct); return NoContent(); }
}
