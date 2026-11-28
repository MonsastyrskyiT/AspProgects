using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UserManager.Data;
using UserManager.DTO;
using UserManager.Models;
using UserManager.Services;

namespace UserManager.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly Microsoft.AspNetCore.Identity.UserManager<AppUser> _identityUsers;
    private readonly RoleManager<IdentityRole<Guid>> _roles;
    private readonly ITokenService _tokens;
    private readonly AppDbContext _db;

    public AuthController(Microsoft.AspNetCore.Identity.UserManager<AppUser> identityUsers,
        RoleManager<IdentityRole<Guid>> roles, ITokenService tokens, AppDbContext db)
    {
        _identityUsers = identityUsers;
        _roles = roles;
        _tokens = tokens;
        _db = db;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var email = request.Email.Trim();
        var fullName = request.FullName.Trim();
        if (await _identityUsers.FindByEmailAsync(email) != null ||
            await _db.UserProfiles.IgnoreQueryFilters().AnyAsync(u => u.Email == email))
            return Conflict(new { Message = "Email already registered" });

        // Both records are stored in the SAME database transaction.
        await using var tx = await _db.Database.BeginTransactionAsync();

        var account = new AppUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            FullName = fullName
        };

        var created = await _identityUsers.CreateAsync(account, request.Password);
        if (!created.Succeeded)
            return BadRequest(created.Errors);

        if (!await _roles.RoleExistsAsync("User"))
        {
            var roleCreated = await _roles.CreateAsync(new IdentityRole<Guid>("User"));
            if (!roleCreated.Succeeded)
                return BadRequest(roleCreated.Errors);
        }

        var roleResult = await _identityUsers.AddToRoleAsync(account, "User");
        if (!roleResult.Succeeded)
            return BadRequest(roleResult.Errors);

        var parts = fullName.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        _db.UserProfiles.Add(new User
        {
            Id = account.Id,
            Email = email,
            FirstName = parts[0],
            LastName = parts.Length > 1 ? parts[1] : "",
            Role = "User",
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false
        });

        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return Ok(new { Message = "User registered", Email = email, Role = "User" });
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var account = await _identityUsers.FindByEmailAsync(request.Email.Trim());
        if (account == null ||
            !await _identityUsers.CheckPasswordAsync(account, request.Password) ||
            !await _db.UserProfiles.AnyAsync(u => u.Id == account.Id))
            return Unauthorized(new { Message = "Invalid login or password" });

        var roles = await _identityUsers.GetRolesAsync(account);
        var token = _tokens.CreateToken(account, roles);

        return Ok(new AuthResponse(token, account.Email!, account.FullName, roles));
    }
}
