namespace Salon.Domain.Common;

/// <summary>
/// Authentication / authorization failure that should map to HTTP 401.
/// Prefer this over <see cref="UnauthorizedAccessException"/> so the VS
/// debugger does not break on first-chance by default.
/// </summary>
public class UnauthorizedException : Exception
{
    public UnauthorizedException(string message) : base(message) { }
}
