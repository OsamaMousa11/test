using COre.Domain.identiity;
using COre.DTo;
using COre.iservice;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SocialX.Core.DTO.AuthenticationDTO;

namespace test_Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AccountController : ControllerBase
    {
        private readonly IAuthenticationServices _authService;
        private readonly IMailingService _mailService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<AccountController> _logger;
        private readonly IOtpService _otpService;

        public AccountController(
            IAuthenticationServices authService,
            IMailingService mailService,
            UserManager<ApplicationUser> userManager,
            ILogger<AccountController> logger,
            IOtpService otpService)
        {
            _authService = authService;
            _mailService = mailService;
            _userManager = userManager;
            _logger = logger;
            _otpService = otpService;
        }

        // ============================================================
        // REGISTER
        // ============================================================
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDTO dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { success = false, message = string.Join(" | ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)) });

            var result = await _authService.RegisterAsync(dto);

            if (result.Message == "Email is already registered!" ||
                result.Message == "Username is already taken!" ||
                result.Message.Contains("|"))
                return BadRequest(new { success = false, message = result.Message });

            await _otpService.SendOtpAsync(dto.Email);

            return Ok(new { success = true, message = result.Message });
        }

        // ============================================================
        // RESEND OTP
        // ============================================================
        [HttpPost("resend-otp")]
        public async Task<IActionResult> ResendOtp([FromBody] ResendOtpDTO dto)
        {
            var user = await _userManager.FindByEmailAsync(dto.Email);

            if (user == null)
                return BadRequest(new { success = false, message = "User not found" });

            if (user.EmailConfirmed)
                return BadRequest(new { success = false, message = "Email already verified" });

            await _otpService.SendOtpAsync(dto.Email);

            return Ok(new { success = true, message = "OTP resent successfully" });
        }

        // ============================================================
        // VERIFY OTP
        // ============================================================
        [HttpPost("verify-otp")]
        public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpDTO dto)
        {
            var error = await _otpService.ValidateOtpAsync(dto.Email, dto.Code);
            if (error != null)
                return BadRequest(new { success = false, message = error });

            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null)
                return BadRequest(new { success = false, message = "User not found" });

            user.EmailConfirmed = true;
            await _userManager.UpdateAsync(user);

            var authResponse = await _authService.GenerateJwtToken(user);
            SetRefreshToken(authResponse.RefreshToken, authResponse.RefreshTokenExpiration);

            return Ok(new
            {
                success = true,
                authResponse.Token,
                authResponse.RefreshToken,
                authResponse.RefreshTokenExpiration,
                authResponse.Email,
                authResponse.Username,
                authResponse.Roles
            });
        }

        // ============================================================
        // LOGIN
        // ============================================================
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDTO dto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                var result = await _authService.LoginAsync(dto);

                if (!result.IsAuthenticated)
                    return BadRequest(new { success = false, message = result.Message });

                SetRefreshToken(result.RefreshToken, result.RefreshTokenExpiration);

                return Ok(new
                {
                    success = true,
                    result.Token,
                    result.Email,
                    result.Username,
                    result.Roles,
                    RefreshToken = result.RefreshToken,
                    RefreshTokenExpiration = result.RefreshTokenExpiration
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Login");
                return StatusCode(500, "Internal Server Error");
            }
        }

        // ============================================================
        // REFRESH TOKEN
        // ============================================================
        [HttpGet("refresh-token")]
        public async Task<IActionResult> RefreshToken()
        {
            try
            {
                var token = Request.Cookies["refreshToken"];
                if (string.IsNullOrEmpty(token))
                    return BadRequest(new { success = false, message = "Refresh token not found" });

                var result = await _authService.RefreshTokenAsync(token);

                if (!result.IsAuthenticated)
                    return BadRequest(new { success = false, message = result.Message });

                SetRefreshToken(result.RefreshToken, result.RefreshTokenExpiration);

                return Ok(new
                {
                    success = true,
                    result.Token,
                    result.Email,
                    result.Username,
                    result.Roles,
                    RefreshToken = result.RefreshToken,
                    RefreshTokenExpiration = result.RefreshTokenExpiration
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in RefreshToken");
                return StatusCode(500, "Internal Server Error");
            }
        }

        // ============================================================
        // REVOKE TOKEN
        // ============================================================
        [HttpPost("revoke-token")]
        public async Task<IActionResult> RevokeToken([FromBody] RevokTokenDTO dto)
        {
            try
            {
                var token = dto.Token ?? Request.Cookies["refreshToken"];
                if (string.IsNullOrEmpty(token))
                    return BadRequest("Token is required");

                var result = await _authService.RevokeTokenAsync(token);

                if (!result)
                    return BadRequest("Invalid or inactive token");

                return Ok(new { message = "Token revoked successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in RevokeToken");
                return StatusCode(500, "Internal Server Error");
            }
        }

        // ============================================================
        // FORGOT PASSWORD
        // ============================================================
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDTO dto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                var user = await _userManager.FindByEmailAsync(dto.Email!);
                if (user == null)
                    return BadRequest(new { success = false, message = "Invalid email" });

                await _otpService.SendOtpAsync(dto.Email!);

                return Ok(new { success = true, message = "OTP sent to your email" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ForgotPassword");
                return StatusCode(500, "Internal Server Error");
            }
        }

        [HttpPost("verify-forgot-password")]
        public async Task<IActionResult> verifyforgotpassword([FromBody] VerifyOtpDTO dto)
        {
            var error = await _otpService.ValidateOtpAsync(dto.Email, dto.Code);
            if (error != null)
                return BadRequest(new { success = false, message = error });

            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null)
                return BadRequest(new { success = false, message = "User not found" });

            // ✅ بتجيب Reset Token عشان يبعته مع الباسورد الجديد
            var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);

            return Ok(new
            {
                success = true,
                message = "OTP verified successfully",
                email = dto.Email,
                resetToken = resetToken
            });
        }

        // ============================================================
        // RESET PASSWORD
        // ============================================================
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDTO dto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                var user = await _userManager.FindByEmailAsync(dto.Email!);
                if (user == null)
                    return BadRequest(new { success = false, message = "Invalid request" });

                var result = await _userManager.ResetPasswordAsync(user, dto.Token!, dto.Password!);

                if (!result.Succeeded)
                    return BadRequest(new
                    {
                        success = false,
                        message = string.Join(" | ", result.Errors.Select(e => e.Description))
                    });

                return Ok(new { success = true, message = "Password reset successful" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ResetPassword");
                return StatusCode(500, "Internal Server Error");
            }
        }

        // ============================================================
        // ROLES - ADMIN ONLY
        // ============================================================
        [Authorize(Roles = "ADMIN")]
        [HttpPost("add-role")]
        public async Task<IActionResult> AddRole([FromBody] AddRoleDTO dto)
        {
            try
            {
                if (!ModelState.IsValid) return BadRequest(ModelState);

                var result = await _authService.AddRoleToUserAsync(dto);

                if (!string.IsNullOrEmpty(result))
                    return BadRequest(result);

                return Ok(new { message = "Role added successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in AddRole");
                return StatusCode(500, "Internal Server Error");
            }
        }

        [Authorize(Roles = "ADMIN")]
        [HttpGet("roles")]
        public async Task<IActionResult> GetRoles()
        {
            try
            {
                var roles = await _authService.GetAllRolesAsync();
                return Ok(roles);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetRoles");
                return StatusCode(500, "Internal Server Error");
            }
        }

        [Authorize(Roles = "ADMIN")]
        [HttpDelete("roles/{roleName}")]
        public async Task<IActionResult> DeleteRole(string roleName)
        {
            try
            {
                var result = await _authService.DeleteRoleAsync(roleName);
                return Ok(new { message = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in DeleteRole");
                return StatusCode(500, "Internal Server Error");
            }
        }

        // ============================================================
        // USERS - ADMIN ONLY
        // ============================================================
        [Authorize(Roles = "ADMIN")]
        [HttpGet("users")]
        public async Task<IActionResult> GetUsers()
        {
            try
            {
                var users = await _authService.GetAllUsersAsync();
                return Ok(users.Select(u => new
                {
                    u.Id,
                    u.UserName,
                    u.Email,
                    u.PhoneNumber
                }));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetUsers");
                return StatusCode(500, "Internal Server Error");
            }
        }

        [Authorize(Roles = "ADMIN")]
        [HttpGet("users/{id}")]
        public async Task<IActionResult> GetUserById(string id)
        {
            try
            {
                var user = await _authService.GetUserByIdAsync(id);
                if (user == null) return NotFound("User not found");

                return Ok(new { user.Id, user.UserName, user.Email, user.PhoneNumber });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetUserById");
                return StatusCode(500, "Internal Server Error");
            }
        }

        [Authorize(Roles = "ADMIN")]
        [HttpPut("update/{id}")]
        public async Task<IActionResult> UpdateUser(string id, [FromBody] UpdateUserDTO dto)
        {
            try
            {
                if (!ModelState.IsValid) return BadRequest(ModelState);

                dto.Id = id;
                var result = await _authService.UpdateUserAsync(dto);

                if (result.Contains("not found"))
                    return NotFound(new { message = result });

                return Ok(new { message = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in UpdateUser");
                return StatusCode(500, "Internal Server Error");
            }
        }

        [Authorize(Roles = "ADMIN")]
        [HttpDelete("users/{id}")]
        public async Task<IActionResult> DeleteUser(string id)
        {
            try
            {
                var result = await _authService.DeleteUserAsync(id);

                if (result.Contains("not found"))
                    return NotFound(result);

                return Ok(new { message = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in DeleteUser");
                return StatusCode(500, "Internal Server Error");
            }
        }

        // ============================================================
        // TEST EMAIL
        // ============================================================
        [HttpGet("test-email")]
        public async Task<IActionResult> TestEmail()
        {
            await _mailService.SendMessageAsync("your_email@gmail.com", "Test", "<h2>Working!</h2>", null);
            return Ok("Sent");
        }

        // ============================================================
        // HELPER
        // ============================================================
        private void SetRefreshToken(string refreshToken, DateTime expires)
        {
            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                Expires = expires,
                SameSite = SameSiteMode.None
            };
            Response.Cookies.Append("refreshToken", refreshToken, cookieOptions);
        }
    }
}