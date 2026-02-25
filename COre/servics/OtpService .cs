using COre.Domain.Entite;
using COre.iservice;
using System.Security.Cryptography;
using COre.iservice;
using COre.IRepo;

namespace COre.servics
{
    public class OtpService : IOtpService
    {
        private readonly IOtpRepository _otpRepository;
        private readonly IMailingService _mailService;

        public OtpService(IOtpRepository otpRepository, IMailingService mailService)
        {
            _otpRepository = otpRepository;
            _mailService = mailService;
        }

        public async Task SendOtpAsync(string email)
        {
            var otp = GenerateOtp();

            await _otpRepository.SaveOtpAsync(email, otp);

            await _mailService.SendMessageAsync(
                email,
                "Verify Your Email",
                $@"
                <h2>Verify Your Account</h2>
                <p>Your OTP Code is:</p>
                <h1 style='font-size:36px; letter-spacing:8px;'>{otp}</h1>
                <p>This code expires in <strong>5 minutes</strong>.</p>
                ",
                null
            );
        }

        public async Task<string?> ValidateOtpAsync(string email, string code)
        {
            var otpRecord = await _otpRepository.GetLatestOtpAsync(email);

            if (otpRecord == null)
                return "Invalid OTP";

            if (otpRecord.ExpirationTime < DateTime.UtcNow)
                return "OTP Expired";

            if (otpRecord.Code.Trim() != code.Trim())
                return "Invalid OTP";

            // ✅ امسح بعد التحقق
            await _otpRepository.DeleteOtpAsync(otpRecord);

            return null; // null = مفيش error
        }

        private string GenerateOtp()
        {
            return Random.Shared.Next(100000, 999999).ToString();
        }
    }
}
