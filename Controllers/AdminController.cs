using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalApp.DAL;

[Authorize]
[Route("api/[controller]")]
[ApiController]
public class AdminController : ControllerBase
{
    private readonly AppDbContext _context;

    public AdminController(AppDbContext context) => _context = context;

    [HttpGet("latest")]
    public async Task<IActionResult> GetLatestOtps([FromQuery] string mobile)
    {
        if (string.IsNullOrWhiteSpace(mobile))
            return BadRequest(new { message = "Mobile number is required." });

        var normalized = mobile.Trim();

        var records = await _context.OtpVerifications
            .AsNoTracking()
            .Where(x => x.MobileNumber == normalized)
            .OrderByDescending(x => x.CreatedDate)
            .ThenByDescending(x => x.Id)
            .Take(3)
            .Select(x => new
            {
                x.Id,
                x.MobileNumber,
                x.Role,
                // Populated only if you added the temporary OtpCode column during SMS outage
                OtpCode = EF.Property<string?>(x, "OtpCode"),
                x.ExpiryTime,
                x.Attempts,
                x.IsVerified,
                x.CreatedDate,
                IsExpired = x.ExpiryTime <= DateTime.UtcNow
            })
            .ToListAsync();

        return Ok(records);
    }
}
