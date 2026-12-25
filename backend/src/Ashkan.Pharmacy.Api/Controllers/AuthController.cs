using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Ashkan.Pharmacy.Application;
using Ashkan.Pharmacy.Domain;
using Ashkan.Pharmacy.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;

namespace Ashkan.Pharmacy.Api.Controllers;

[ApiController]
[Route("api/auth")]
[EnableRateLimiting("auth")]
public sealed class AuthController(
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn,
    PharmacyDbContext db,
    IConfiguration config) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Length > 120)
            return BadRequest(new { message = "نام و نام خانوادگی معتبر نیست." });

        var email = request.Email.Trim();
        var user = new ApplicationUser
        {
            UserName = email, Email = email, FullName = request.FullName.Trim(),
            PhoneNumber = request.PhoneNumber
        };
        var result = await users.CreateAsync(user, request.Password);
        if (!result.Succeeded)
            return BadRequest(new { errors = result.Errors.Select(error => error.Description) });
        await users.AddToRoleAsync(user, "Customer");
        await WriteAudit("RegistrationSucceeded", user.Id);
        return Ok(await CreateToken(user));
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            await WriteAudit("LoginFailed", "unknown");
            return Unauthorized(new { message = "ایمیل یا گذرواژه صحیح نیست." });
        }

        var result = await signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (result.IsLockedOut)
        {
            await WriteAudit("LoginLockedOut", user.Id);
            return StatusCode(StatusCodes.Status423Locked, new { message = "به دلیل تلاش‌های ناموفق، ورود موقتاً مسدود شده است." });
        }
        if (!result.Succeeded)
        {
            await WriteAudit("LoginFailed", user.Id);
            return Unauthorized(new { message = "ایمیل یا گذرواژه صحیح نیست." });
        }
        await WriteAudit("LoginSucceeded", user.Id);
        return Ok(await CreateToken(user));
    }

    private async Task WriteAudit(string action, string subjectId)
    {
        db.AuditEvents.Add(new AuditEvent
        {
            ActorUserId = subjectId == "unknown" ? "" : subjectId,
            Action = action, EntityType = "Authentication", EntityId = subjectId,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
        });
        await db.SaveChangesAsync();
    }

    private async Task<AuthResponse> CreateToken(ApplicationUser user)
    {
        var roles = await users.GetRolesAsync(user);
        var minutes = int.TryParse(config["Jwt:ExpiryMinutes"], out var configured) ? Math.Clamp(configured, 5, 60) : 30;
        var expiry = DateTime.UtcNow.AddMinutes(minutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Email, user.Email ?? ""),
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.FullName)
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Secret"]!));
        var token = new JwtSecurityToken(config["Jwt:Issuer"], config["Jwt:Audience"], claims,
            expires: expiry, signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new AuthResponse(new JwtSecurityTokenHandler().WriteToken(token), expiry,
            user.Email ?? "", user.FullName, roles.ToArray());
    }
}
