namespace tutorias.Services
{
    public interface IEmailSenderService
    {
        Task SendEmailAsync(string toEmail, string subject, string textContent);
        Task SendConfirmationEmailAsync(string toEmail, string codigo, string nombreUsuario);
        Task SendPasswordResetEmailAsync(string toEmail, string codigo, string nombreUsuario);
    }
}
