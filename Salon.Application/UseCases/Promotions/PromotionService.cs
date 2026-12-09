using Salon.Application.Email;
using Salon.Domain.Common;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;

namespace Salon.Application.UseCases.Promotions;

public sealed class PromotionDraft
{
    public string? Title { get; set; }
    public string? Detail { get; set; }
    public DateTime? StartsOn { get; set; }
    public DateTime? EndsOn { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed record PromotionView(
    int Id,
    string Title,
    string Detail,
    string? StartsOn,
    string? EndsOn,
    bool IsActive,
    int MailedCount,
    string? MailedAt);

public sealed record PromotionSaveResult(PromotionView Offer, int Mailed, bool SmtpReady, string Note);

public sealed record PublicPromotion(int Id, string Title, string Detail, string? EndsOn);

public sealed class PromotionService
{
    private readonly IPromotionRepository _promotions;
    private readonly ICustomerRepository _customers;
    private readonly IBookingMailer _mailer;

    public PromotionService(
        IPromotionRepository promotions,
        ICustomerRepository customers,
        IBookingMailer mailer)
    {
        _promotions = promotions;
        _customers = customers;
        _mailer = mailer;
    }

    public async Task<IReadOnlyList<PromotionView>> ListAsync()
        => (await _promotions.ListAsync()).Select(Map).ToList();

    public async Task<IReadOnlyList<PublicPromotion>> PublicAsync()
    {
        var today = DateTime.Today;
        var rows = await _promotions.ListPublicAsync(today);
        return rows
            .Select(row => new PublicPromotion(
                row.Id,
                row.Title,
                row.Detail,
                row.EndsOn?.ToString("dd/MM/yyyy")))
            .ToList();
    }

    public async Task<PromotionSaveResult> CreateAsync(PromotionDraft draft, CancellationToken cancellationToken = default)
    {
        var promotion = new Promotion(draft.Title, draft.Detail, draft.StartsOn, draft.EndsOn, draft.IsActive);
        await _promotions.AddAsync(promotion);
        return await AnnounceAsync(promotion, cancellationToken, created: true, requireActive: true);
    }

    public async Task<PromotionView> UpdateAsync(int id, PromotionDraft draft)
    {
        var promotion = await FindAsync(id);
        promotion.Apply(draft.Title, draft.Detail, draft.StartsOn, draft.EndsOn, draft.IsActive);
        await _promotions.UpdateAsync(promotion);
        return Map(promotion);
    }

    public async Task DeleteAsync(int id)
    {
        var promotion = await FindAsync(id);
        await _promotions.DeleteAsync(promotion);
    }

    public Task<PromotionSaveResult> SendAsync(int id, CancellationToken cancellationToken = default)
        => AnnounceExistingAsync(id, cancellationToken);

    private async Task<PromotionSaveResult> AnnounceExistingAsync(int id, CancellationToken cancellationToken)
    {
        var promotion = await FindAsync(id);
        return await AnnounceAsync(promotion, cancellationToken, created: false, requireActive: false);
    }

    private async Task<PromotionSaveResult> AnnounceAsync(
        Promotion promotion,
        CancellationToken cancellationToken,
        bool created,
        bool requireActive)
    {
        var ready = _mailer.Ready(EmailPurpose.Offer);
        if (requireActive && !promotion.IsActive)
            return new PromotionSaveResult(Map(promotion), 0, ready, "Quedó guardada. No se envió porque está inactiva.");

        if (!ready)
        {
            return new PromotionSaveResult(
                Map(promotion),
                0,
                false,
                "Quedó guardada. Activa la plantilla «Oferta» y el servidor de correo para avisar a los clientes.");
        }

        var people = await _customers.ListEmailRecipientsAsync();
        if (people.Count == 0)
            return new PromotionSaveResult(Map(promotion), 0, true, "Quedó guardada. Ningún cliente tiene correo.");

        var values = new Dictionary<string, string>
        {
            ["oferta"] = promotion.Title,
            ["detalle"] = string.IsNullOrWhiteSpace(promotion.Detail) ? "Pregunta en el salón." : promotion.Detail,
            ["vigencia"] = Vigencia(promotion)
        };

        var sent = 0;
        foreach (var person in people)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await _mailer.TrySendCustomerAsync(
                    EmailPurpose.Offer, person.FirstName, person.Email, values, cancellationToken))
                sent++;
        }

        if (sent > 0)
        {
            promotion.MarkMailed(sent, DateTime.UtcNow);
            await _promotions.UpdateAsync(promotion);
        }

        var note = sent == 0
            ? "Quedó guardada, pero el correo no salió. Revisa el servidor en Configuración."
            : created
                ? $"Se avisó a {sent} clientes."
                : $"Se volvió a avisar a {sent} clientes.";
        return new PromotionSaveResult(Map(promotion), sent, true, note);
    }

    private async Task<Promotion> FindAsync(int id)
        => await _promotions.GetAsync(id)
           ?? throw new DomainException("Promotion missing.", "No encontramos esa oferta.");

    private static PromotionView Map(Promotion promotion) => new(
        promotion.Id,
        promotion.Title,
        promotion.Detail,
        Format(promotion.StartsOn),
        Format(promotion.EndsOn),
        promotion.IsActive,
        promotion.MailedCount,
        promotion.MailedAt?.ToLocalTime().ToString("yyyy-MM-dd HH:mm"));

    private static string? Format(DateTime? value) => value?.ToString("yyyy-MM-dd");

    private static string Vigencia(Promotion promotion)
    {
        if (promotion.StartsOn is null && promotion.EndsOn is null)
            return "Hasta nuevo aviso";
        if (promotion.EndsOn is null)
            return $"Desde el {promotion.StartsOn:dd/MM/yyyy}";
        if (promotion.StartsOn is null)
            return $"Hasta el {promotion.EndsOn:dd/MM/yyyy}";
        return $"Del {promotion.StartsOn:dd/MM/yyyy} al {promotion.EndsOn:dd/MM/yyyy}";
    }
}
