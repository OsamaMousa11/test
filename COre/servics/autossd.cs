using COre.Domain.identiity;
using COre.iservice;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SocialX.Core.DTO.AuthenticationDTO;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace COre.servics
{
    public class AuthenticationServices : IAuthenticationServices
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly JwtDTO _jwt;

        public AuthenticationServices(
            UserManager<ApplicationUser> userManager,
            RoleManager<ApplicationRole> roleManager,
            IOptions<JwtDTO> jwt)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _jwt = jwt.Value;
        }

        public async Task<AuthenticationResponse> LoginAsync(LoginDTO loginDTO)
        {
            var input = loginDTO.UserName.Trim();

            var user = await _userManager.FindByEmailAsync(input)
                       ?? await _userManager.FindByNameAsync(input);

            if (user is null || !await _userManager.CheckPasswordAsync(user, loginDTO.Password))
                return new AuthenticationResponse { Message = "Email or Password is incorrect!" };

            if (!user.EmailConfirmed)
                return new AuthenticationResponse { Message = "Please verify your email first." };

            var authResponse = await GenerateJwtToken(user);

    
            if (user.RefreshTokens.Any(x => x.IsActive))
            {
                var activeToken = user.RefreshTokens.First(x => x.IsActive);
                authResponse.RefreshToken = activeToken.Token;
                authResponse.RefreshTokenExpiration = activeToken.ExpiredOn;
            }
            else
            {
                var newRefreshToken = GenerateRefreshToken();
                authResponse.RefreshToken = newRefreshToken.Token;
                authResponse.RefreshTokenExpiration = newRefreshToken.ExpiredOn;
                user.RefreshTokens.Add(newRefreshToken);
                await _userManager.UpdateAsync(user);
            }

            return authResponse;
        }

        public async Task<AuthenticationResponse> RefreshTokenAsync(string token)
        {
            var user = _userManager.Users.SingleOrDefault(x => x.RefreshTokens.Any(rt => rt.Token == token));
            if (user == null)
                return new AuthenticationResponse { Message = "Invalid token" };

            var refreshToken = user.RefreshTokens.Single(rt => rt.Token == token);
            if (!refreshToken.IsActive)
                return new AuthenticationResponse { Message = "Inactive token" };

     
            refreshToken.RevokedOn = DateTime.UtcNow;
            var newRefreshToken = GenerateRefreshToken();
            user.RefreshTokens.Add(newRefreshToken);
            await _userManager.UpdateAsync(user);

            var authResponse = await GenerateJwtToken(user);
            authResponse.RefreshToken = newRefreshToken.Token;
            authResponse.RefreshTokenExpiration = newRefreshToken.ExpiredOn;

            return authResponse;
        }

        public async Task<bool> RevokeTokenAsync(string token)
        {
            var user = _userManager.Users.SingleOrDefault(x => x.RefreshTokens.Any(rt => rt.Token == token));
            if (user == null) return false;

            var refreshToken = user.RefreshTokens.Single(rt => rt.Token == token);
            if (!refreshToken.IsActive) return false;

            refreshToken.RevokedOn = DateTime.UtcNow;
            await _userManager.UpdateAsync(user);
            return true;
        }

        public async Task<AuthenticationResponse> GenerateJwtToken(ApplicationUser user)
        {
            var userClaims = await _userManager.GetClaimsAsync(user);
            var roles = await _userManager.GetRolesAsync(user);
            var roleClaims = roles.Select(role => new Claim(ClaimTypes.Role, role)).ToList();

            var claims = new[]
            {
        new Claim(JwtRegisteredClaimNames.Sub, user.UserName),
        new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        new Claim(JwtRegisteredClaimNames.Email, user.Email),
        new Claim("uid", user.Id.ToString())
    }
            .Union(userClaims)
            .Union(roleClaims);

            var symmetricSecurityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key));
            var signingCredentials = new SigningCredentials(symmetricSecurityKey, SecurityAlgorithms.HmacSha256);

            var jwtToken = new JwtSecurityToken(
                issuer: _jwt.Issuer,
                audience: _jwt.Audience,
                claims: claims,
                expires: DateTime.UtcNow.AddDays(_jwt.DurationInDays),
                signingCredentials: signingCredentials);

            
            var refreshToken = GenerateRefreshToken();
            user.RefreshTokens.Add(refreshToken);
            await _userManager.UpdateAsync(user);

            return new AuthenticationResponse
            {
                Token = new JwtSecurityTokenHandler().WriteToken(jwtToken),
                Email = user.Email,
                Username = user.UserName,
                Roles = roles.ToList(),
                Message = "Success",
                IsAuthenticated = true,
                RefreshToken = refreshToken.Token,
                RefreshTokenExpiration = refreshToken.ExpiredOn
            };
        }

        private RefreshToken GenerateRefreshToken()
        {
            byte[] bytes = new byte[64];
            RandomNumberGenerator.Fill(bytes);
            return new RefreshToken
            {
                CreatedOn = DateTime.UtcNow,
                ExpiredOn = DateTime.UtcNow.AddDays(10),
                Token = Convert.ToBase64String(bytes)
            };
        }

        // ========================= Role Management ============================= //

        public async Task<string> AddRoleToUserAsync(AddRoleDTO model)
        {
            var role = await _roleManager.FindByNameAsync(model.RoleName);
            if (role == null)
            {
                var createResult = await _roleManager.CreateAsync(new ApplicationRole { Name = model.RoleName });
                if (!createResult.Succeeded)
                    return string.Join(", ", createResult.Errors.Select(e => e.Description));
            }

            var user = await _userManager.FindByIdAsync(model.UserID.ToString());
            if (user == null) return "User not found.";

            if (await _userManager.IsInRoleAsync(user, model.RoleName))
                return "User is already assigned to this role.";

            var result = await _userManager.AddToRoleAsync(user, model.RoleName);
            return result.Succeeded ? null : string.Join(", ", result.Errors.Select(e => e.Description));
        }

        public async Task<IEnumerable<ApplicationRole>> GetAllRolesAsync()
        {
            return _roleManager.Roles.ToList();
        }

        public async Task<string> DeleteRoleAsync(string roleName)
        {
            var role = await _roleManager.FindByNameAsync(roleName);
            if (role == null) return "Role not found";

            var result = await _roleManager.DeleteAsync(role);
            return result.Succeeded ? "Role deleted successfully"
                                    : string.Join(", ", result.Errors.Select(e => e.Description));
        }

        // ========================= User Management ============================= //

        public async Task<IEnumerable<ApplicationUser>> GetAllUsersAsync()
        {
            return _userManager.Users.ToList();
        }

        public async Task<ApplicationUser?> GetUserByIdAsync(string id)
        {
            return await _userManager.FindByIdAsync(id);
        }

        public async Task<string> UpdateUserAsync(UpdateUserDTO dto)
        {
            var user = await _userManager.FindByIdAsync(dto.Id);
            if (user == null) return "User not found!";

            if (!string.IsNullOrEmpty(dto.Email) && dto.Email != user.Email)
            {
                if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(dto.Email))
                    return "Invalid email format!";

                var existing = await _userManager.FindByEmailAsync(dto.Email);
                if (existing != null && existing.Id != user.Id)
                    return "Email is already registered!";
            }

            if (!string.IsNullOrEmpty(dto.UserName) && dto.UserName != user.UserName)
            {
                var existing = await _userManager.FindByNameAsync(dto.UserName);
                if (existing != null && existing.Id != user.Id)
                    return "Username is already registered!";
            }

            if (!string.IsNullOrEmpty(dto.NewPassword))
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var resetResult = await _userManager.ResetPasswordAsync(user, token, dto.NewPassword);
                if (!resetResult.Succeeded)
                    return string.Join(", ", resetResult.Errors.Select(e => e.Description));
            }

            user.Email = dto.Email ?? user.Email;
            user.UserName = dto.UserName ?? user.UserName;
            user.PhoneNumber = dto.PhoneNumber ?? user.PhoneNumber;

            var result = await _userManager.UpdateAsync(user);
            return result.Succeeded ? "User updated successfully"
                                    : string.Join(", ", result.Errors.Select(e => e.Description));
        }

        public async Task<string> DeleteUserAsync(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return "User not found";

            var result = await _userManager.DeleteAsync(user);
            return result.Succeeded ? "User deleted successfully"
                                    : string.Join(", ", result.Errors.Select(e => e.Description));
        }

        public async Task<AuthenticationResponse> RegisterAsync(RegisterDTO registerDTO)
        {
         
            var existingUser = await _userManager.FindByEmailAsync(registerDTO.Email);

            if (existingUser != null)
            {
                if (!existingUser.EmailConfirmed)
                {
                
                    existingUser.UserName = registerDTO.UserName;
                    await _userManager.UpdateAsync(existingUser);

                    return new AuthenticationResponse
                    {
                        Message = "Account exists but not verified. OTP resent.",
                        IsAuthenticated = false,
                        Email = existingUser.Email,
                        Username = existingUser.UserName
                    };
                }

                return new AuthenticationResponse
                {
                    Message = "Email is already registered!",
                    IsAuthenticated = false
                };
            }

            var existingUsername = await _userManager.FindByNameAsync(registerDTO.UserName);

            if (existingUsername != null)
            {
           
                if (!existingUsername.EmailConfirmed)
                {
                    await _userManager.DeleteAsync(existingUsername);
                }
                else
                {
                    return new AuthenticationResponse
                    {
                        Message = "Username is already taken!",
                        IsAuthenticated = false
                    };
                }
            }

         
            var user = new ApplicationUser
            {
                UserName = registerDTO.UserName,
                Email = registerDTO.Email,
                EmailConfirmed = false
            };

            var result = await _userManager.CreateAsync(user, registerDTO.Password);

            if (!result.Succeeded)
                return new AuthenticationResponse
                {
                    Message = string.Join(" | ", result.Errors.Select(e => e.Description)),
                    IsAuthenticated = false
                };

      
            var roleName = registerDTO.RolesOption == RolesOption.ADMIN ? "ADMIN" : "USER";

            if (!await _roleManager.RoleExistsAsync(roleName))
                await _roleManager.CreateAsync(new ApplicationRole { Name = roleName });

            await _userManager.AddToRoleAsync(user, roleName);

            return new AuthenticationResponse
            {
                Message = "OTP sent to your email.",
                IsAuthenticated = false,
                Email = user.Email,
                Username = user.UserName
            };
        }
    }
}