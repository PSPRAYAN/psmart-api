using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

using PersonalApp.DAL;
using PersonalApp.Model;
using PersonalApp.Services;

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Cryptography;

namespace PersonalApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly ISmsService _smsService;

        public AuthController(
            AppDbContext context,
            IConfiguration configuration,
            ISmsService smsService)
        {
            _context = context;
            _configuration = configuration;
            _smsService = smsService;
        }

        // =============================================
        // 1. SIGNUP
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

            bool usernameExists = await _context.Users
                .AnyAsync(x =>
                    x.UserName == user.UserName.Trim());

            if (usernameExists)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Username already registered."
                });
            }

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
        // 2. LOGIN / SEND OTP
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

            string? mobile = NormalizeMobile(request.MobileNumber);

            if (mobile == null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Enter a valid 10-digit mobile number."
                });
            }

            if (string.IsNullOrWhiteSpace(request.Role))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Role is required."
                });
            }

            string fullMobile = "+91" + mobile;

            // Find registered user
            var user = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    (x.Mobile == mobile ||
                     x.Mobile == fullMobile ||
                     x.Mobile == "91" + mobile)
                    && x.Role == request.Role);

            // Avoid revealing registration status
            if (user == null)
            {
                return Ok(new
                {
                    success = true,
                    message = "If registered, an OTP will be sent."
                });
            }

            string? hashKey = _configuration["Otp:HashKey"];

            if (string.IsNullOrWhiteSpace(hashKey))
            {
                return StatusCode(503, new
                {
                    success = false,
                    message = "OTP service is not configured."
                });
            }

            bool allowManualFallback = _configuration.GetValue<bool>("Otp:AllowManualFallback");

            // Generate four-digit OTP
            string otp = OtpHelper.GenerateOtp();

            // Invalidate previous OTPs
            var previousOtps = await _context.OtpVerifications
                .Where(x =>
                    x.MobileNumber == mobile &&
                    x.Role == user.Role &&
                    !x.IsVerified)
                .ToListAsync();

            foreach (var oldOtp in previousOtps)
            {
                oldOtp.ExpiryTime = DateTime.UtcNow;
            }

            // Create OTP record
            var otpRecord = new OtpVerification
            {
                MobileNumber = mobile,
                Role = user.Role,
                OtpCode = allowManualFallback ? otp : null,
                OtpHash = OtpHelper.GenerateHash(
                    otp,
                    mobile,
                    user.Role,
                    hashKey),
                ExpiryTime = DateTime.UtcNow.AddMinutes(5),
                Attempts = 0,
                IsVerified = false,
                CreatedDate = DateTime.UtcNow
            };

            _context.OtpVerifications.Add(otpRecord);
            await _context.SaveChangesAsync();

            // Send OTP through 2Factor
            bool smsSent;

            try
            {
                smsSent = await _smsService.SendOtpAsync(mobile, otp);
            }
            catch (HttpRequestException)
            {
                smsSent = false;
            }

            if (!smsSent)
            {
                if (allowManualFallback)
                {
                    // Keep the 5-minute ExpiryTime so the user can verify the OTP shared by Admin
                    return Ok(new
                    {
                        success = true,
                        fallback = true,
                        message = "SMS service unavailable. Contact admin for OTP."
                    });
                }

                otpRecord.ExpiryTime = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                return StatusCode(502, new
                {
                    success = false,
                    message = "Unable to send OTP. Please try again."
                });
            }

            return Ok(new
            {
                success = true,
                message = "If registered, an OTP will be sent."
            });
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

            if (!Regex.IsMatch(otp, @"^[0-9]{4}$"))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Enter a valid 4-digit OTP."
                });
            }

            if (string.IsNullOrWhiteSpace(request.Role))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Role is required."
                });
            }

            string fullMobile = "+91" + mobile;

            // Find registered user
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

            string? hashKey =
                _configuration["Otp:HashKey"];

            if (string.IsNullOrWhiteSpace(hashKey))
            {
                return StatusCode(503, new
                {
                    success = false,
                    message = "OTP service is unavailable."
                });
            }

            // Get latest active OTP
            var otpRecord = await _context.OtpVerifications
                .Where(x =>
                    x.MobileNumber == mobile &&
                    x.Role == user.Role &&
                    !x.IsVerified)
                .OrderByDescending(x => x.CreatedDate)
                .FirstOrDefaultAsync();

            if (otpRecord == null)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Invalid or expired OTP."
                });
            }

            // Check expiry
            if (otpRecord.ExpiryTime <= DateTime.UtcNow)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "OTP expired. Please request a new OTP."
                });
            }

            // Maximum five attempts
            if (otpRecord.Attempts >= 5)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Maximum OTP attempts exceeded."
                });
            }

            // Generate entered OTP hash
            string enteredHash = OtpHelper.GenerateHash(
                otp,
                mobile,
                user.Role,
                hashKey);

            bool isValid =
                CryptographicOperations.FixedTimeEquals(
                    Convert.FromHexString(enteredHash),
                    Convert.FromHexString(otpRecord.OtpHash));

            if (!isValid)
            {
                otpRecord.Attempts++;

                await _context.SaveChangesAsync();

                return Unauthorized(new
                {
                    success = false,
                    message = "Invalid or expired OTP."
                });
            }

            // Mark OTP as verified
            otpRecord.IsVerified = true;

            await _context.SaveChangesAsync();

            // Generate existing JWT
            string token = GenerateJwtToken(user);

            // Preserve existing LoginResponse
            return Ok(new LoginResponse
            {
                Token = token,
                UserId = user.UserId,
                UserName = user.UserName,
                Mobile = user.Mobile,
                Role = user.Role
            });
        }

        // =============================================
        // 4. EXISTING JWT GENERATION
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

        public string Role { get; set; }
            = string.Empty;
    }

    public class MobileOtpVerifyRequest
    {
        public string MobileNumber { get; set; }
            = string.Empty;

        public string Otp { get; set; }
            = string.Empty;

        public string Role { get; set; }
            = string.Empty;
    }
}