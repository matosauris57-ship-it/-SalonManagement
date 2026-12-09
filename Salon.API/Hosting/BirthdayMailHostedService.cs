using Salon.Application.UseCases.Birthdays;

namespace Salon.API.Hosting;

/// <summary>Cada hora envía el correo de cumpleaños del día, una sola vez por año.</summary>
public sealed class BirthdayMailHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<BirthdayMailHostedService> _logger;

    public BirthdayMailHostedService(IServiceScopeFactory scopes, ILogger<BirthdayMailHostedService> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(40), stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopes.CreateScope();
                var mail = scope.ServiceProvider.GetRequiredService<BirthdayMailService>();
                var result = await mail.SendTodayAsync(stoppingToken);
                if (result.Sent > 0)
                    _logger.LogInformation("Correos de cumpleaños enviados: {Sent}.", result.Sent);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "No se pudieron revisar los cumpleaños.");
            }

            try
            {
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }
}
