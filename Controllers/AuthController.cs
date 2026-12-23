using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

using PersonalApp.DAL;
using PersonalApp.Model;

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;

using Microsoft.IdentityModel.Tokens;

using Twilio;
using Twilio.Rest.Verify.V2.Service;

namespace PersonalApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;

        public AuthController(
            AppDbContext context,
            IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        // =============================================
        // 1. SIGNUP
        // Username and Mobile are mandatory
        // =============================================

        [AllowAnonymous]
        [HttpPost("signup")]
        public async Task<IActionResult> Signup(
            [FromBody] User user)
        {
            if (user == null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Invalid user data."
                });
            }

            if (string.IsNullOrWhiteSpace(user.UserName))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Username is required."
                });
            }

            string? mobile = NormalizeMobile(user.Mobile);

            if (mobile == null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Valid 10-digit mobile number is mandatory."
                });
            }

            // Check duplicate username
            bool usernameExists = await _context.Users
                .AnyAsync(x => x.UserName == user.UserName.Trim());

            if (usernameExists)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Username already registered."
                });
            }

            // Check duplicate mobile number
            string fullMobile = "+91" + mobile;

            bool mobileExists = await _context.Users
    .AnyAsync(x =>
        (x.Mobile == mobile ||
         x.Mobile == fullMobile ||
         x.Mobile == "91" + mobile)
        && x.Role == user.Role);


            if (mobileExists)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Mobile number already registered."
                });
            }

            user.UserName = user.UserName.Trim();
            user.Mobile = mobile;

            if (string.IsNullOrWhiteSpace(user.Address))
            {
                user.Address = "xxx";
            }

            _context.Users.Add(user);

            await _context.SaveChangesAsync();

            return Ok(new
            {
                success = true,
                message = "User registered successfully.",
                userId = user.UserId,
                userName = user.UserName,
                mobile = user.Mobile
            });
        }

        // =============================================
        // 2. LOGIN USING MOBILE NUMBER
        // No password required
        // Sends SMS OTP
        // =============================================

        [AllowAnonymous]
        [HttpPost("login")]
        [HttpPost("send-otp")]
        public async Task<IActionResult> Login(
            [FromBody] MobileLoginRequest request)
        {
            if (request == null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Mobile number is required."
                });
            }

            string? mobile = NormalizeMobile(
                request.MobileNumber);

            if (mobile == null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Enter a valid 10-digit mobile number."
                });
            }

            string fullMobile = "+91" + mobile;

            // Verify registered mobile number
            var user = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.Mobile == mobile ||
                    x.Mobile == fullMobile ||
                    x.Mobile == "91" + mobile);

            // Same response for registered and unregistered
            // numbers to avoid user enumeration.
            if (user == null)
            {
                return Ok(new
                {
                    success = true,
                    message = "If registered, an OTP will be sent."
                });
            }
            string? accountSid =
                _configuration["Twilio:AccountSid"];

            string? authToken =
                _configuration["Twilio:AuthToken"];

            string? serviceSid =
                _configuration["Twilio:VerifyServiceSid"];

            if (string.IsNullOrWhiteSpace(accountSid) ||
                string.IsNullOrWhiteSpace(authToken) ||
                string.IsNullOrWhiteSpace(serviceSid))
            {
                return StatusCode(503, new
                {
                    success = false,
                    message = "OTP service is not configured."
                });
            }

            try
            {
                TwilioClient.Init(accountSid, authToken);

                var verification =
                    await VerificationResource.CreateAsync(
                        to: fullMobile,
                        channel: "sms",
                        pathServiceSid: serviceSid
                    );

                if (verification.Status == "pending")
                {
                    return Ok(new
                    {
                        success = true,
                        message = "If registered, an OTP will be sent."
                    });
                }

                return StatusCode(502, new
                {
                    success = false,
                    message = "Unable to initiate OTP."
                });
            }
            catch (Twilio.Exceptions.ApiException)
            {
                return StatusCode(502, new
                {
                    success = false,
                    message = "Unable to send OTP."
                });
            }
        }

        // =============================================
        // 3. VERIFY OTP AND GENERATE JWT
        // =============================================

        [AllowAnonymous]
        [HttpPost("verify-otp")]
        public async Task<IActionResult> VerifyOtp(
            [FromBody] MobileOtpVerifyRequest request)
        {
            if (request == null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Invalid request."
                });
            }

            string? mobile = NormalizeMobile(
                request.MobileNumber);

            if (mobile == null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Invalid mobile number."
                });
            }

            string otp = request.Otp?.Trim() ?? "";

            if (!Regex.IsMatch(otp, @"^[0-9]{4,10}$"))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Invalid OTP."
                });
            }

            string fullMobile = "+91" + mobile;

            // Get existing registered user
            var user = await _context.Users
         .AsNoTracking()
         .FirstOrDefaultAsync(x =>
             (x.Mobile == mobile ||
              x.Mobile == fullMobile ||
              x.Mobile == "91" + mobile)
             && x.Role == request.Role);

            if (user == null)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Invalid mobile number or OTP."
                });
            }

            // Read Twilio configuration
            string? accountSid =
                  _configuration["Twilio:AccountSid"];

            string? authToken =
                _configuration["Twilio:AuthToken"];

            string? serviceSid =
                _configuration["Twilio:VerifyServiceSid"];

            if (string.IsNullOrWhiteSpace(accountSid) ||
                string.IsNullOrWhiteSpace(authToken) ||
                string.IsNullOrWhiteSpace(serviceSid))
            {
                return StatusCode(503, new
                {
                    success = false,
                    message = "OTP service is unavailable."
                });
            }

            try
            {
                TwilioClient.Init(accountSid, authToken);

                // Verify OTP using Twilio
                var verificationCheck =
                    await VerificationCheckResource.CreateAsync(
                        to: fullMobile,
                        code: otp,
                        pathServiceSid: serviceSid
                    );

                if (verificationCheck.Status != "approved")
                {
                    return Unauthorized(new
                    {
                        success = false,
                        message = "Invalid or expired OTP."
                    });
                }

                // Generate existing JWT token
                string token = GenerateJwtToken(user);

                // Preserve existing LoginResponse structure
                return Ok(new LoginResponse
                {
                    Token = token,
                    UserId = user.UserId,
                    UserName = user.UserName,
                    Mobile = user.Mobile,
                    Role = user.Role
                });
            }
            catch (Twilio.Exceptions.ApiException)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Invalid or expired OTP."
                });
            }
        }

        // =============================================
        // 4. EXISTING JWT GENERATION LOGIC
        // Moved into reusable method
        // =============================================

        private string GenerateJwtToken(User user)
        {
            var claims = new[]
            {
                new Claim(
                    ClaimTypes.Name,
                    user.UserName),

                new Claim(
                    ClaimTypes.Role,
                    user.Role),

                new Claim(
                    "UserId",
                    user.UserId.ToString())
            };

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(
                    _configuration["Jwt:Key"]!));

            var creds = new SigningCredentials(
                key,
                SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(8),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler()
                .WriteToken(token);
        }

        // =============================================
        // 5. MOBILE NUMBER NORMALIZATION
        // Supports Indian mobile numbers
        // =============================================

        private static string? NormalizeMobile(
            string? mobileNumber)
        {
            if (string.IsNullOrWhiteSpace(mobileNumber))
            {
                return null;
            }

            string mobile = mobileNumber.Trim()
                .Replace(" ", "")
                .Replace("-", "");

            if (mobile.StartsWith("+91"))
            {
                mobile = mobile.Substring(3);
            }
            else if (mobile.StartsWith("91") &&
                     mobile.Length == 12)
            {
                mobile = mobile.Substring(2);
            }

            if (!Regex.IsMatch(
                mobile,
                @"^[6-9][0-9]{9}$"))
            {
                return null;
            }

            return mobile;
        }
    }

    // =============================================
    // REQUEST MODELS
    // =============================================

    public class MobileLoginRequest
    {
        public string MobileNumber { get; set; }
            = string.Empty;
        public string Role { get; set; } = string.Empty;
    }

    public class MobileOtpVerifyRequest
    {
        public string MobileNumber { get; set; }
            = string.Empty;

        public string Otp { get; set; }
            = string.Empty;
        public string Role { get; set; } = string.Empty;
    }
}