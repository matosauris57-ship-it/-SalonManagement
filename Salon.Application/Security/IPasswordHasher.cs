namespace Salon.Application.Security;

/// <summary>
/// Password hashing contract. Implementation lives in Infrastructure (BCrypt).
/// </summary>
public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}
