using Azure;
using Azure.Communication.Email;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace tutorias.Services
{
    public class AzureEmailService : IEmailSenderService
    {
        private readonly string? _connectionString;
        private readonly string? _senderAddress;
        private readonly ILogger<AzureEmailService> _logger;

        public AzureEmailService(IConfiguration configuration, ILogger<AzureEmailService> logger)
        {
            _connectionString = configuration["AZURE_COMMUNICATION_SERVICES_CONNECTION_STRING"]
                                ?? Environment.GetEnvironmentVariable("AZURE_COMMUNICATION_SERVICES_CONNECTION_STRING");
            _senderAddress = configuration["EMAIL_SENDER_ADDRESS"]
                             ?? Environment.GetEnvironmentVariable("EMAIL_SENDER_ADDRESS");
            _logger = logger;
        }

        public async Task SendEmailAsync(string toEmail, string subject, string textContent)
        {
            if (string.IsNullOrWhiteSpace(_connectionString) || string.IsNullOrWhiteSpace(_senderAddress))
            {
                _logger.LogWarning("[ADVERTENCIA] Azure Communication Services no está configurado (falta connection string o remitente). No se envió el correo a {ToEmail}.", toEmail);
                return;
            }

            try
            {
                var emailClient = new EmailClient(_connectionString);
                var emailMessage = new EmailMessage(
                    senderAddress: _senderAddress,
                    recipientAddress: toEmail,
                    content: new EmailContent(subject) { PlainText = textContent });

                var emailSendOperation = await emailClient.SendAsync(WaitUntil.Started, emailMessage);
                _logger.LogInformation("[INFO] Correo enviado vía Azure Communication Services a {ToEmail}. OperationId: {OpId}", toEmail, emailSendOperation.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[ERROR] Error al enviar correo vía Azure Communication Services a {ToEmail}", toEmail);
                throw;
            }
        }

        // Texto simple y sin enlaces: el filtro institucional retenía los correos con enlace.
        public Task SendConfirmationEmailAsync(string toEmail, string codigo, string nombreUsuario)
            => SendEmailAsync(toEmail, "Código de confirmación - Tutorías IPN",
                $"Hola {nombreUsuario}:\n\n" +
                $"Tu código para confirmar tu cuenta del Sistema de Tutorías es: {codigo}\n\n" +
                "Escríbelo en la pantalla de confirmación. Vence en menos de 10 minutos.\n\n" +
                "Si no solicitaste este registro, ignora este mensaje.");

        public Task SendPasswordResetEmailAsync(string toEmail, string codigo, string nombreUsuario)
            => SendEmailAsync(toEmail, "Código para restablecer tu contraseña - Tutorías IPN",
                $"Hola {nombreUsuario}:\n\n" +
                $"Tu código para restablecer la contraseña es: {codigo}\n\n" +
                "Escríbelo en la pantalla de nueva contraseña. Vence en 5 minutos.\n\n" +
                "Si no lo solicitaste, ignora este mensaje. Tu contraseña actual sigue siendo válida.");
    }
}
