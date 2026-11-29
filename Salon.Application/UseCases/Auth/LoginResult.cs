namespace Salon.Application.UseCases.Auth;

/// <summary>
/// Result of a login attempt. Auth failures are expected control flow —
/// they must not throw (avoids debugger breaks and keeps controllers clean).
/// </summary>
public sealed class LoginResult
{
    public bool Succeeded { get; private init; }
    public LoginResponse? Response { get; private init; }
    public string Error { get; private init; } = string.Empty;

    public static LoginResult Success(LoginResponse response) => new()
    {
        Succeeded = true,
        Response = response
    };

    public static LoginResult Failure(string error) => new()
    {
        Succeeded = false,
        Error = error
    };
}
