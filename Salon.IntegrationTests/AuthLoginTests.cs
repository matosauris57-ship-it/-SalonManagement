using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Salon.Application.UseCases.Auth;

namespace Salon.IntegrationTests;

public class AuthLoginTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public AuthLoginTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Login_WithBootstrappedOwner_ReturnsTokens()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginCommand
        {
            Email = _factory.OwnerEmail,
            Password = _factory.OwnerPassword
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        body.Should().NotBeNull();
        body!.Token.Should().NotBeNullOrWhiteSpace();
        body.RefreshToken.Should().NotBeNullOrWhiteSpace();
        body.MustChangePassword.Should().BeTrue();
    }

    [Fact]
    public async Task Login_InvalidCredentials_ReturnsUnauthorized()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginCommand
        {
            Email = $"nobody.{Guid.NewGuid():N}@example.test",
            Password = "Aa1!" + Guid.NewGuid().ToString("N")
        });

        response.StatusCode.Should().BeOneOf(HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests);
    }
}
