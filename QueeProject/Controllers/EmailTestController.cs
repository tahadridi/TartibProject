using Microsoft.AspNetCore.Mvc;
using QueeProject.Services;

namespace QueeProject.Controllers
{
    public class EmailTestController : Controller
    {
        private readonly IEmailService _emailService;
        private readonly ITicketService _ticketService;
        private readonly ILogger<EmailTestController> _logger;

        public EmailTestController(IEmailService emailService, ITicketService ticketService, ILogger<EmailTestController> logger)
        {
            _emailService = emailService;
            _ticketService = ticketService;
            _logger = logger;
        }

        [HttpPost("/email/test/confirmation")]
        public async Task<IActionResult> Confirmation(string to, string ticket = "T-TEST", int position = 1, int estimated = 5, string? token = null, string? qr = null)
        {
            if (string.IsNullOrEmpty(to)) return BadRequest("to required");

            string? qrImage = qr;
            if (string.IsNullOrEmpty(qrImage) && !string.IsNullOrEmpty(token))
            {
                var t = await _ticketService.GetTicketByTokenAsync(token);
                qrImage = t?.QRCode;
            }

            try
            {
                await _emailService.SendTicketConfirmationAsync(to, ticket, position, estimated, qrImage);
                return Ok($"confirmation email sent to {to}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "email test confirmation failed");
                return Problem(detail: ex.Message);
            }
        }

        [HttpPost("/email/test/turn")]
        public async Task<IActionResult> Turn(string to, string ticket = "T-TEST", string counter = "C1")
        {
            if (string.IsNullOrEmpty(to)) return BadRequest("to required");
            try
            {
                await _emailService.SendTurnNotificationAsync(to, ticket, counter);
                return Ok($"turn email sent to {to}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "email test turn failed");
                return Problem(detail: ex.Message);
            }
        }

        [HttpPost("/email/test/absent")]
        public async Task<IActionResult> Absent(string to, string ticket = "T-TEST")
        {
            if (string.IsNullOrEmpty(to)) return BadRequest("to required");
            try
            {
                await _emailService.SendAbsentNotificationAsync(to, ticket);
                return Ok($"absent email sent to {to}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "email test absent failed");
                return Problem(detail: ex.Message);
            }
        }
    }
}
