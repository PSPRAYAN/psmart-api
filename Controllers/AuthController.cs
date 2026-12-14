using Microsoft.AspNetCore.Mvc;
using PersonalApp.DAL;
using PersonalApp.Model;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace PersonalApp.Controllers
{
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;

        public AuthController(AppDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        [HttpPost("signup")]
        public IActionResult Signup([FromBody] User user)
        {
            if (user == null)
            {
                return BadRequest("Invalid User Data");
            }

            if (string.IsNullOrEmpty(user.UserName))
            {
                return BadRequest("Username Required");
            }
            if (user.Address == null)
                user.Address = "xxx";
            _context.Users.Add(user);
            _context.SaveChanges();

            return Ok(new
            {
                Message = "User Registered Successfully",
                UserId = user.UserId
            });
        }
        [HttpPost("login")]
        public IActionResult Login([FromBody] User user)
        {
            var result = _context.Users.FirstOrDefault(x =>
                x.UserName == user.UserName &&
                x.Password == user.Password);

            if (result == null)
            {
                return Unauthorized("Invalid Login");
            }

            var claims = new[]
            {
        new Claim(ClaimTypes.Name,result.UserName),
        new Claim(ClaimTypes.Role,result.Role),
        new Claim("UserId",result.UserId.ToString())
    };

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(
                _configuration["Jwt:Key"]));

            var creds = new SigningCredentials(
                key,
                SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.Now.AddHours(8),
                signingCredentials: creds);

            return Ok(new LoginResponse
            {
                Token = new JwtSecurityTokenHandler()
                        .WriteToken(token),

                UserId = result.UserId,
                UserName = result.UserName,
                Mobile = result.Mobile,
                Role = result.Role
            });
        }
    }
}
