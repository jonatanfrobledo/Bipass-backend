using System.Net;
using System.Net.Mail;
using System.Text;
using Application.Interfaces;
using Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Infraestructure.Services
{
    public class EmailNotificationService : IEmailNotificationService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailNotificationService> _logger;

        public EmailNotificationService(
            IConfiguration configuration,
            ILogger<EmailNotificationService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendOrderConfirmationAsync(Order order)
        {
            try
            {
                string recipientEmail = order.User?.Email ?? string.Empty;
                string subject = $"Confirmación de compra - Orden #{order.Id} (BIPASS)";

                var bodyBuilder = new StringBuilder();
                bodyBuilder.AppendLine($"¡Gracias por tu compra en BIPASS! Orden #{order.Id}");
                bodyBuilder.AppendLine($"Total abonado: ${order.TotalAmount:N2}");

                if (order.OrderItems != null && order.OrderItems.Any())
                {
                    bodyBuilder.AppendLine("Detalle de entradas:");
                    foreach (var item in order.OrderItems)
                    {
                        string ticketName = item.TicketType?.Name ?? $"TicketType #{item.TicketTypeId}";
                        bodyBuilder.AppendLine($"- {ticketName} x{item.Quantity} (${item.UnitPrice:N2} c/u)");
                    }
                }

                string body = bodyBuilder.ToString();

                _logger.LogInformation(
                    "Notificación de compra generada | Destinatario: {Recipient} | Asunto: {Subject} | Detalle: {Body}",
                    string.IsNullOrWhiteSpace(recipientEmail) ? "sin-correo-registrado" : recipientEmail,
                    subject,
                    body
                );

                string? host = _configuration["EmailSettings:Host"];
                string? from = _configuration["EmailSettings:From"];

                if (string.IsNullOrWhiteSpace(host) ||
                    string.IsNullOrWhiteSpace(from) ||
                    string.IsNullOrWhiteSpace(recipientEmail))
                {
                    return;
                }

                int port = int.TryParse(_configuration["EmailSettings:Port"], out int parsedPort)
                    ? parsedPort
                    : 587;

                bool enableSsl = bool.TryParse(_configuration["EmailSettings:EnableSsl"], out bool parsedSsl)
                    ? parsedSsl
                    : true;

                string? user = _configuration["EmailSettings:User"];
                string? password = _configuration["EmailSettings:Password"];

                using var client = new SmtpClient(host, port)
                {
                    EnableSsl = enableSsl
                };

                if (!string.IsNullOrWhiteSpace(user) && !string.IsNullOrWhiteSpace(password))
                {
                    client.Credentials = new NetworkCredential(user, password);
                }

                using var mailMessage = new MailMessage(from, recipientEmail, subject, body);
                await client.SendMailAsync(mailMessage);
            }
            catch (Exception ex)
            {
                // Nunca interrumpir una orden aprobada por un fallo de correo o red.
                _logger.LogWarning(ex, "No se pudo enviar el correo de confirmación para la orden #{OrderId}.", order.Id);
            }
        }
    }
}