using Salon.Domain.Common;

namespace Salon.Domain.Entities;

/// <summary>
/// Represents a salon customer — the central entity of the whole system.
/// Every booking and every payment traces back to a customer record.
/// </summary>
public class Customer : AuditableEntity
{
    // ── Identity ──────────────────────────────────────────────────────

    /// <summary>Database primary key.</summary>
    public int Id { get; private set; }

    // ── Personal details ──────────────────────────────────────────────

    /// <summary>First name. Required.</summary>
    public string FirstName { get; private set; } = string.Empty;

    /// <summary>Last name. Required.</summary>
    public string LastName { get; private set; } = string.Empty;

    /// <summary>
    /// Primary contact phone number.
    /// This is the main lookup field used by reception when a customer arrives.
    /// </summary>
    public string Phone { get; private set; } = string.Empty;

    /// <summary>
    /// Optional email address. Must be unique when provided.
    /// Used for appointment reminders and marketing communications.
    /// </summary>
    public string? Email { get; private set; }

    /// <summary>
    /// Optional date of birth. Used for birthday promotions and identity verification.
    /// Stored as date only — no time component needed.
    /// </summary>
    public DateTime? DateOfBirth { get; private set; }

    /// <summary>Año en el que ya se envió el correo de cumpleaños. Evita repetirlo.</summary>
    public int? BirthdayMailYear { get; private set; }

    // ── Salon-specific ────────────────────────────────────────────────

    /// <summary>
    /// Freetext notes about this customer written by staff.
    /// Used for: allergies, colour formulas, product preferences, medical notes,
    /// e.g. "Allergic to PPD. Always use X colour brand. Prefers quiet stylist."
    /// Maximum 2000 characters.
    /// </summary>
    public string? Notes { get; private set; }

    /// <summary>
    /// UTC timestamp of the customer's most recent completed appointment.
    /// Updated automatically whenever a booking for this customer is completed.
    /// Used for "lapsed customer" reports (not visited in 90+ days).
    /// </summary>
    public DateTime? LastVisitAt { get; private set; }

    /// <summary>How many free washes have already been handed over at reception.</summary>
    public int LoyaltyGiftsRedeemed { get; private set; }

    /// <summary>
    /// Percent-points already spent in the public shop. One star is 100.
    /// The free wash and the shop share this pool.
    /// </summary>
    public int LoyaltyPointsSpent { get; private set; }

    // ── EF Core ───────────────────────────────────────────────────────

    /// <summary>Required by EF Core. Do not call directly.</summary>
    protected Customer() { }

    // ── Constructor ───────────────────────────────────────────────────

    /// <summary>
    /// Creates a new customer record.
    /// </summary>
    /// <param name="firstName">First name. Required.</param>
    /// <param name="lastName">Last name. Required.</param>
    /// <param name="phone">Contact phone. Required — main lookup field at reception.</param>
    /// <param name="email">Optional email. Must be unique when provided.</param>
    /// <param name="dateOfBirth">Optional date of birth for birthday promotions.</param>
    /// <exception cref="DomainException">Thrown when any required field is blank.</exception>
    public Customer(string firstName, string lastName, string phone,
        string? email = null, DateTime? dateOfBirth = null)
    {
        if (string.IsNullOrWhiteSpace(firstName))
            throw new DomainException("First name is required.");
        if (string.IsNullOrWhiteSpace(lastName))
            throw new DomainException("Last name is required.");
        if (string.IsNullOrWhiteSpace(phone))
            throw new DomainException("Phone number is required.");

        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        Phone = phone.Trim();
        Email = NormaliseEmail(email);
        DateOfBirth = dateOfBirth?.Date;
    }

    // ── State-change methods ──────────────────────────────────────────

    /// <summary>
    /// Updates the customer's personal details.
    /// Cannot be called on a soft-deleted record.
    /// </summary>
    /// <param name="firstName">New first name. Required.</param>
    /// <param name="lastName">New last name. Required.</param>
    /// <param name="phone">New phone number. Required.</param>
    /// <param name="email">New email, or null to clear.</param>
    /// <param name="dateOfBirth">New date of birth, or null to clear.</param>
    /// <exception cref="DomainException">Thrown when the record is deleted or a required field is blank.</exception>
    public void UpdateDetails(string firstName, string lastName, string phone,
        string? email = null, DateTime? dateOfBirth = null)
    {
        if (IsDeleted)
            throw new DomainException("Cannot update a deleted customer record.");
        if (string.IsNullOrWhiteSpace(firstName))
            throw new DomainException("First name is required.");
        if (string.IsNullOrWhiteSpace(lastName))
            throw new DomainException("Last name is required.");
        if (string.IsNullOrWhiteSpace(phone))
            throw new DomainException("Phone number is required.");

        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        Phone = phone.Trim();
        Email = NormaliseEmail(email);
        DateOfBirth = dateOfBirth?.Date;
    }

    /// <summary>
    /// Updates the staff notes for this customer (allergies, colour formula, preferences).
    /// </summary>
    /// <param name="notes">New notes text. Maximum 2000 characters. Pass null to clear.</param>
    /// <exception cref="DomainException">Thrown when notes exceed 2000 characters or record is deleted.</exception>
    public void UpdateNotes(string? notes)
    {
        if (IsDeleted)
            throw new DomainException("Cannot update a deleted customer record.");
        if (notes?.Length > 2000)
            throw new DomainException("Notes cannot exceed 2000 characters.");

        Notes = notes?.Trim();
    }

    /// <summary>
    /// Records the timestamp of the customer's most recent completed visit.
    /// Called by the booking completion flow, not directly by the user.
    /// </summary>
    /// <param name="visitedAt">UTC timestamp of the completed booking.</param>
    public void RecordVisit(DateTime visitedAt)
    {
        if (LastVisitAt == null || visitedAt > LastVisitAt)
            LastVisitAt = visitedAt;
    }

    /// <summary>
    /// Hands over one free wash at reception. Ten stars leave the same pool the shop spends.
    /// </summary>
    public void RedeemGift(int earnedPercent)
    {
        if (IsDeleted)
            throw new DomainException("Cannot update a deleted customer record.", "Esa ficha ya no está.");

        if (AvailablePercent(earnedPercent) < 1000)
            throw new DomainException("Gift is not ready.", "Todavía no llega a las diez estrellas.");

        LoyaltyGiftsRedeemed++;
    }

    /// <summary>Spends shop points. <paramref name="percent"/> is the cost times 100.</summary>
    public void SpendPoints(int percent, int earnedPercent)
    {
        if (IsDeleted)
            throw new DomainException("Cannot update a deleted customer record.", "Esa ficha ya no está.");
        if (percent <= 0)
            throw new DomainException("Invalid cost.", "Ese premio no tiene un costo válido.");
        if (AvailablePercent(earnedPercent) < percent)
            throw new DomainException("Not enough points.", "No te alcanzan los puntos.");

        checked
        {
            LoyaltyPointsSpent += percent;
        }
    }

    /// <summary>Returns points when reception cancels a pending redemption.</summary>
    public void RefundPoints(int percent)
    {
        if (percent <= 0)
            return;

        LoyaltyPointsSpent = Math.Max(0, LoyaltyPointsSpent - percent);
    }

    private int AvailablePercent(int earnedPercent)
    {
        var available = earnedPercent - LoyaltyGiftsRedeemed * 1000 - LoyaltyPointsSpent;
        return available < 0 ? 0 : available;
    }

    // ── Computed properties ───────────────────────────────────────────

    /// <summary>Full display name, e.g. "Jane Smith".</summary>
    public string FullName => $"{FirstName} {LastName}";

    // ── Private helpers ───────────────────────────────────────────────

    private static string? NormaliseEmail(string? email)
        => string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
}