using Microsoft.AspNetCore.Identity;
using SocialX.Core.DTO.AuthenticationDTO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace COre.Domain.identiity
{
    public class ApplicationUser : IdentityUser<Guid>
    {
        public ICollection<RefreshToken>? RefreshTokens { get; set; }
        public string? EmailConfirmationOtp { get; set; }
public DateTime? OtpExpiration { get; set; }
    }
}


