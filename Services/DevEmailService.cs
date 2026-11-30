using Microsoft.Extensions.Logging;

namespace tutorias.Services
{
    public class DevEmailService : IEmailSenderService
    {
        private readonly ILogger<DevEmailService> _logger;

        public DevEmailService(ILogger<DevEmailService> logger)
        {
            _logger = logger;
        }

        public Task SendEmailAsync(string toEmail, string subject, string textContent)
        {
            _logger.LogInformation("================== [DEV EMAIL SIMULATOR] ==================");
            _logger.LogInformation("Para: {ToEmail}", toEmail);
            _logger.LogInformation("Asunto: {Subject}", subject);
            _logger.LogInformation("Contenido: {Contenido}", textContent);
            _logger.LogInformation("===========================================================");
            return Task.CompletedTask;
        }

        public Task SendConfirmationEmailAsync(string toEmail, string codigo, string nombreUsuario)
        {
            _logger.LogWarning("[DEV CODIGO DE CONFIRMACION] Para: {ToEmail} ({Nombre}): {Codigo}", toEmail, nombreUsuario, codigo);
            return Task.CompletedTask;
        }

        public Task SendPasswordResetEmailAsync(string toEmail, string codigo, string nombreUsuario)
        {
            _logger.LogWarning("[DEV CODIGO DE RECUPERACION] Para: {ToEmail} ({Nombre}): {Codigo}", toEmail, nombreUsuario, codigo);
            return Task.CompletedTask;
        }
    }
}
