using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UserManagement.Data;
using UserManagement.Dtos;
using UserManagement.Models;

namespace UserManagement.Controllers;

[ApiController]
[Route("api/users")]
[Authorize] // every endpoint requires a valid token unless stated otherwise
public class UsersController(AppDbContext db) : ControllerBase
{
    // Any authenticated user
    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> Me()
    {
        var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await Query().FirstOrDefaultAsync(u => u.Id == id);
        return user is null ? NotFound() : ToDto(user);
    }

    // Manager or Admin (policy-based)
    [HttpGet, Authorize(Policy = "ManagerOrAdmin")]
    public async Task<IEnumerable<UserDto>> List() =>
        (await Query().OrderBy(u => u.Id).ToListAsync()).Select(ToDto);

    [HttpGet("{id:int}"), Authorize(Policy = "ManagerOrAdmin")]
    public async Task<ActionResult<UserDto>> Get(int id)
    {
        var user = await Query().FirstOrDefaultAsync(u => u.Id == id);
        return user is null ? NotFound() : ToDto(user);
    }

    // Admin only (role-based)
    [HttpPut("{id:int}/roles"), Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> AssignRole(int id, AssignRoleRequest req)
    {
        var user = await db.Users.Include(u => u.UserRoles).FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound();
        var role = await db.Roles.FirstOrDefaultAsync(r => r.Name == req.Role);
        if (role is null) return BadRequest(new { error = "Unknown role." });

        if (user.UserRoles.All(ur => ur.RoleId != role.Id))
        {
            user.UserRoles.Add(new UserRole { RoleId = role.Id });
            await db.SaveChangesAsync();
        }
        return NoContent();
    }

    [HttpDelete("{id:int}/roles/{roleName}"), Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> RemoveRole(int id, string roleName)
    {
        var ur = await db.UserRoles.Include(x => x.Role)
            .FirstOrDefaultAsync(x => x.UserId == id && x.Role.Name == roleName);
        if (ur is null) return NotFound();

        // Safety: don't let an admin strip their own Admin role.
        var currentId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (id == currentId && roleName == Roles.Admin)
            return BadRequest(new { error = "You cannot remove your own Admin role." });

        db.UserRoles.Remove(ur);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("{id:int}/active"), Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> SetActive(int id, [FromQuery] bool value)
    {
        var user = await db.Users.FindAsync(id);
        if (user is null) return NotFound();
        user.IsActive = value;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}"), Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await db.Users.FindAsync(id);
        if (user is null) return NotFound();
        db.Users.Remove(user);
        await db.SaveChangesAsync();
        return NoContent();
    }

    private IQueryable<User> Query() =>
        db.Users.AsNoTracking().Include(u => u.UserRoles).ThenInclude(ur => ur.Role);

    private static UserDto ToDto(User u) =>
        new(u.Id, u.Username, u.Email, u.IsActive, u.UserRoles.Select(r => r.Role.Name));
}
