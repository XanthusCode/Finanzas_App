using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Finanzas.Application.Services
{
    // Envía correos por Brevo si Brevo:ApiKey está configurada; si no, por Resend.
    // Brevo (gratis, 300/día) permite usar un Gmail verificado como remitente sin
    // tener dominio propio. Resend sin dominio verificado solo entrega al dueño de la cuenta.
    public class EmailService(HttpClient http, IConfiguration config, ILogger<EmailService> logger)
    {
        private readonly HttpClient _http = http;
        private readonly IConfiguration _config = config;
        private readonly ILogger<EmailService> _logger = logger;

        public async Task EnviarAsync(string destinatario, string asunto, string html)
        {
            if (Configurada(_config["Brevo:ApiKey"]))
            {
                await EnviarBrevoAsync(destinatario, asunto, html);
                return;
            }
            if (Configurada(_config["Resend:ApiKey"]))
            {
                await EnviarResendAsync(destinatario, asunto, html);
                return;
            }
            _logger.LogWarning("Ni Brevo:ApiKey ni Resend:ApiKey están configuradas; se omite el email a {Destinatario}", destinatario);
        }

        private static bool Configurada(string? key) =>
            !string.IsNullOrWhiteSpace(key) && !key.StartsWith("CHANGE_ME");

        private async Task EnviarBrevoAsync(string destinatario, string asunto, string html)
        {
            // El remitente debe estar verificado en Brevo (Senders, Domains & Dedicated IPs → Senders).
            var fromEmail = _config["Brevo:FromEmail"];
            if (string.IsNullOrWhiteSpace(fromEmail) || !fromEmail.Contains('@'))
            {
                _logger.LogError("Brevo:FromEmail no configurado (debe ser un correo verificado en Brevo); se omite el email a {Destinatario}", destinatario);
                return;
            }
            var fromName = _config["Brevo:FromName"] ?? "Finanzas App";

            var req = new HttpRequestMessage(HttpMethod.Post, "https://api.brevo.com/v3/smtp/email")
            {
                Content = JsonContent.Create(new
                {
                    sender = new { name = fromName, email = fromEmail },
                    to = new[] { new { email = destinatario } },
                    subject = asunto,
                    htmlContent = html,
                })
            };
            req.Headers.Add("api-key", _config["Brevo:ApiKey"]);
            req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            var res = await _http.SendAsync(req);
            if (!res.IsSuccessStatusCode)
            {
                var body = await res.Content.ReadAsStringAsync();
                _logger.LogError("Brevo respondió {Status} al enviar a {Destinatario}: {Body}", res.StatusCode, destinatario, body);
            }
        }

        private async Task EnviarResendAsync(string destinatario, string asunto, string html)
        {
            // Resend exige "correo@dominio" o "Nombre <correo@dominio>"; un nombre solo da 422.
            var from = _config["Resend:FromEmail"];
            if (string.IsNullOrWhiteSpace(from) || !from.Contains('@'))
                from = "Finanzas App <onboarding@resend.dev>";

            var req = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails")
            {
                Content = JsonContent.Create(new { from, to = new[] { destinatario }, subject = asunto, html })
            };
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _config["Resend:ApiKey"]);

            var res = await _http.SendAsync(req);
            if (!res.IsSuccessStatusCode)
            {
                var body = await res.Content.ReadAsStringAsync();
                _logger.LogError("Resend respondió {Status} al enviar a {Destinatario}: {Body}", res.StatusCode, destinatario, body);
            }
        }
    }
}
