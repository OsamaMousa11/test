using COre.Domain.Entite;

namespace COre.IRepo
{
    public interface IOtpRepository
    {
        Task SaveOtpAsync(string email, string code);
        Task<EmailOtp?> GetLatestOtpAsync(string email);
        Task DeleteOtpAsync(EmailOtp otp);
        Task DeleteAllOtpsAsync(string email);
    }
}
