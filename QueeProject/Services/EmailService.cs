using System.Net;
using System.Net.Mail;
using System.Text;
using System.Net.Mime;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace QueeProject.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _config;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration config, ILogger<EmailService> logger)
        {
            _config = config;
            _logger = logger;
        }

        private async Task SendAsync(string toEmail, string subject, string htmlBody)
        {
            var smtpUser = _config["EmailSettings:Email"];
            var smtpPass = _config["EmailSettings:Password"];
            var fromDisplay = _config["EmailSettings:DisplayName"] ?? "Tartib";

            if (string.IsNullOrEmpty(smtpUser) || string.IsNullOrEmpty(smtpPass))
            {
                _logger.LogWarning("SMTP credentials are not configured (EmailSettings)");
                return;
            }

            var mail = new MailMessage();
            mail.From = new MailAddress(smtpUser, fromDisplay);
            mail.To.Add(new MailAddress(toEmail));
            mail.Subject = subject;
            mail.Body = htmlBody ?? string.Empty;
            mail.IsBodyHtml = true;

            using var client = new SmtpClient("smtp.gmail.com", 587)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(smtpUser, smtpPass),
                DeliveryMethod = SmtpDeliveryMethod.Network,
                Timeout = 100000
            };

            try
            {
                _logger.LogInformation("Sending SMTP email to {to} from {from}", toEmail, smtpUser);
                await client.SendMailAsync(mail);
                _logger.LogInformation("✅ SMTP email sent to {to}", toEmail);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send SMTP email to {to}", toEmail);
            }
        }

        // Email de confirmation après prise de ticket
        public async Task SendTicketConfirmationAsync(string email, string ticketNumber, int position, int estimatedTime, string? qrImage)
        {
            var subject = $"✅ Votre ticket Tartib : {ticketNumber}";

            var htmlWithoutQr = $@"<div style='font-family:Arial,sans-serif;max-width:500px;margin:0 auto;background:#0a0e1a;border-radius:16px;overflow:hidden;'><div style='padding:32px;text-align:center;'><h1 style='color:#00d4ff;font-size:3rem;margin:0;letter-spacing:-2px;'>{ticketNumber}</h1><p style='color:#64748b;margin-top:8px;font-size:1rem;'>Votre ticket a été créé avec succès</p></div><div style='background:#111827;padding:24px;border-top:1px solid #1e2d45;'><table style='width:100%;border-collapse:collapse;'><tr><td style='color:#64748b;padding:10px 0;border-bottom:1px solid #1e2d45;'>Position dans la file</td><td style='color:#e8edf5;font-weight:bold;text-align:right;padding:10px 0;border-bottom:1px solid #1e2d45;'>{position}</td></tr><tr><td style='color:#64748b;padding:10px 0;'>Temps d'attente estimé</td><td style='color:#f59e0b;font-weight:bold;text-align:right;padding:10px 0;'>~{estimatedTime} minutes</td></tr></table><p style='color:#64748b;font-size:0.82rem;margin-top:20px;text-align:center;'>Vous recevrez un autre email dès que votre tour arrive.<br/>Gardez ce ticket précieusement. 🎟</p></div></div>";

            // If no QR or not a data URI, send simple HTML (most clients won't render data URIs)
            if (string.IsNullOrEmpty(qrImage) || !qrImage.StartsWith("data:image", StringComparison.OrdinalIgnoreCase))
            {
                await SendAsync(email, subject, htmlWithoutQr);
                return;
            }

            try
            {
                // Extract base64 payload
                var comma = qrImage.IndexOf(',');
                var base64 = comma >= 0 ? qrImage[(comma + 1) ..] : qrImage;
                var imageBytes = Convert.FromBase64String(base64);

                var contentId = Guid.NewGuid().ToString();

                // Insert image reference before the final closing tags
                var imgHtml = $"<div style='text-align:center;padding:12px;'><img src='cid:{contentId}' alt='QR Code' style='max-width:220px;border-radius:12px;'/></div>";
                var htmlWithCid = htmlWithoutQr.Replace("</div></div>", imgHtml + "</div></div>");

                using var mail = new MailMessage();
                var smtpUser = _config["EmailSettings:Email"];
                var fromDisplay = _config["EmailSettings:DisplayName"] ?? "Tartib";
                mail.From = new MailAddress(smtpUser, fromDisplay);
                mail.To.Add(new MailAddress(email));
                mail.Subject = subject;
                mail.IsBodyHtml = true;

                var alternate = AlternateView.CreateAlternateViewFromString(htmlWithCid, null, MediaTypeNames.Text.Html);
                var stream = new System.IO.MemoryStream(imageBytes);
                var linked = new LinkedResource(stream, MediaTypeNames.Image.Png)
                {
                    ContentId = contentId,
                    TransferEncoding = System.Net.Mime.TransferEncoding.Base64
                };
                alternate.LinkedResources.Add(linked);
                mail.AlternateViews.Add(alternate);

                using var client = new SmtpClient("smtp.gmail.com", 587)
                {
                    EnableSsl = true,
                    Credentials = new NetworkCredential(_config["EmailSettings:Email"], _config["EmailSettings:Password"]),
                    DeliveryMethod = SmtpDeliveryMethod.Network,
                    Timeout = 100000
                };

                _logger.LogInformation("Sending confirmation email with inline QR to {to}", email);
                await client.SendMailAsync(mail);
                _logger.LogInformation("✅ Confirmation email with QR sent to {to}", email);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send confirmation email with QR to {to}", email);
                // fallback: send without QR
                await SendAsync(email, subject, htmlWithoutQr);
            }
        }

        // Email quand c'est le tour du client
        public Task SendTurnNotificationAsync(string email, string ticketNumber, string counterName)
        {
            var subject = $"🔔 C'est votre tour ! – {ticketNumber}";
            var html = $@"<div style='font-family:Arial,sans-serif;max-width:500px;margin:0 auto;background:#0a0e1a;border-radius:16px;overflow:hidden;'><div style='padding:32px;text-align:center;'><div style='font-size:3rem;'>🔔</div><h1 style='color:#00d4ff;margin:12px 0 4px;'>C'est votre tour !</h1><p style='color:#e8edf5;font-size:1.1rem;margin:0;'>Ticket <strong>{ticketNumber}</strong></p></div><div style='background:#111827;padding:24px;border-top:1px solid #1e2d45;text-align:center;'><p style='color:#64748b;margin:0 0 8px;'>Rendez-vous immédiatement au</p><h2 style='color:#10b981;margin:0;font-size:1.8rem;'>{counterName}</h2><p style='color:#64748b;font-size:0.82rem;margin-top:16px;'>⚠️ Vous avez 2 minutes pour vous présenter,<br/>passé ce délai votre ticket sera marqué absent.</p></div></div>";
            return SendAsync(email, subject, html);
        }

        // Email when ticket is marked absent
        public Task SendAbsentNotificationAsync(string email, string ticketNumber)
        {
            var subject = $"⚠️ Ticket absent – {ticketNumber}";
            var html = $@"<div style='font-family:Arial,sans-serif;max-width:500px;margin:0 auto;background:#0a0e1a;border-radius:16px;overflow:hidden;'><div style='padding:32px;text-align:center;'><h1 style='color:#f97316;font-size:2.5rem;margin:0;'>{ticketNumber}</h1><p style='color:#e8edf5;margin-top:8px;font-size:1rem;'>Votre ticket a été marqué absent. Si vous pensez que c'est une erreur, veuillez contacter le guichet.</p></div><div style='background:#111827;padding:24px;border-top:1px solid #1e2d45;text-align:center;'><p style='color:#64748b;font-size:0.9rem;margin-top:8px;'>Vous pouvez réessayer ou prendre un nouveau ticket.</p></div></div>";
            return SendAsync(email, subject, html);
        }
    }
}
