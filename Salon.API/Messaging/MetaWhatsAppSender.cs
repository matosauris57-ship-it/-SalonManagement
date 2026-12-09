using System.Net.Http.Headers;
using System.Net.Http.Json;
using Salon.Application.Messaging;

namespace Salon.API.Messaging;

public sealed class MetaWhatsAppSender : IWhatsAppSender
{
    private readonly HttpClient _http;
    private readonly WhatsAppSettings _settings;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<MetaWhatsAppSender> _logger;

    public MetaWhatsAppSender(
        HttpClient http,
        WhatsAppSettings settings,
        IHostEnvironment environment,
        ILogger<MetaWhatsAppSender> logger)
    {
        _http = http;
        _settings = settings;
        _environment = environment;
        _logger = logger;
    }

    public async Task SendCodeAsync(string phoneDigits, string code, CancellationToken cancellationToken = default)
    {
        var body = $"IVE Beauty: tu código es {code}. Caduca en 10 minutos. Si no lo pediste, ignóralo.";
        if (!_settings.Enabled
            || string.IsNullOrWhiteSpace(_settings.Token)
            || string.IsNullOrWhiteSpace(_settings.PhoneNumberId))
        {
            _logger.LogWarning("WhatsApp no está configurado. No se envió el código a {Phone}.", PhoneDigits.Mask(phoneDigits));
            if (_environment.IsDevelopment())
                _logger.LogWarning("Código de prueba, solo en desarrollo: {Body}", body);
            return;
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"https://graph.facebook.com/v21.0/{_settings.PhoneNumberId}/messages");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _settings.Token);
        request.Content = JsonContent.Create(new
        {
            messaging_product = "whatsapp",
            to = phoneDigits,
            type = "text",
            text = new { body }
        });

        using var response = await _http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("WhatsApp respondió {Status} al enviar a {Phone}.", (int)response.StatusCode, PhoneDigits.Mask(phoneDigits));
            throw new InvalidOperationException("WhatsApp send failed.");
        }
    }
}
