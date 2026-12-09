using FluentAssertions;
using Moq;
using Salon.Application.Auth;
using Salon.Application.Security;
using Salon.Application.UseCases.Auth;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;
using Salon.Tests.Helpers;

namespace Salon.Tests.Auth.LoginHandlerTests.Failure_Cases;

public class LoginHandlerTests_FailureCases
{
    private const string ValidPassword = "Password1!";

    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<ITokenService> _tokenService = new();
    private readonly Mock<IRolePermissionStore> _permissions = new();
    private readonly Mock<IStaffRepository> _staff = new();
    private readonly LoginHandler _handler;

    public LoginHandlerTests_FailureCases()
    {
        _tokenService
            .Setup(t => t.CreateTokenPair(It.IsAny<User>()))
            .Returns((User u) => new TokenPair(
                "jwt-token", "refresh-token",
                DateTime.UtcNow.AddHours(1), DateTime.UtcNow.AddDays(7),
                u.Id, u.Email, u.Role, u.MustChangePassword));

        _permissions.Setup(p => p.Get(It.IsAny<string>())).Returns(Array.Empty<string>());
        _staff.Setup(r => r.GetByEmailAsync(It.IsAny<string>())).ReturnsAsync((Staff?)null);

        _handler = new LoginHandler(
            _userRepo.Object,
            _hasher.Object,
            _tokenService.Object,
            _permissions.Object,
            _staff.Object);
    }

    [Fact]
    public async Task Handle_EmailNotRegistered_ReturnsFailure()
    {
        _userRepo
            .Setup(r => r.GetByEmailAsync("ghost@salon.co.za"))
            .ReturnsAsync((User?)null);

        var result = await _handler.Handle(new LoginCommand
        {
            Email = "ghost@salon.co.za",
            Password = ValidPassword
        });

        result.Succeeded.Should().BeFalse();
        result.Error.Should().Be("Invalid credentials.");
        result.Response.Should().BeNull();
    }

    [Fact]
    public async Task Handle_WrongPassword_ReturnsFailure()
    {
        var user = new UserBuilder()
            .WithEmail("owner@salon.co.za")
            .WithHashedPassword("hashed_pw")
            .Build();

        _userRepo.Setup(r => r.GetByEmailAsync("owner@salon.co.za")).ReturnsAsync(user);
        _hasher.Setup(h => h.Verify("WrongPassword1!", "hashed_pw")).Returns(false);

        var result = await _handler.Handle(new LoginCommand
        {
            Email = "owner@salon.co.za",
            Password = "WrongPassword1!"
        });

        result.Succeeded.Should().BeFalse();
        result.Error.Should().Be("Invalid credentials.");
    }

    [Fact]
    public async Task Handle_InactiveAccount_ReturnsFailure()
    {
        var user = new UserBuilder()
            .WithEmail("owner@salon.co.za")
            .WithHashedPassword("hashed_pw")
            .Build();
        user.Deactivate();

        _userRepo.Setup(r => r.GetByEmailAsync("owner@salon.co.za")).ReturnsAsync(user);
        _hasher.Setup(h => h.Verify(ValidPassword, "hashed_pw")).Returns(true);

        var result = await _handler.Handle(new LoginCommand
        {
            Email = "owner@salon.co.za",
            Password = ValidPassword
        });

        result.Succeeded.Should().BeFalse();
        result.Error.Should().Contain("deactivated");
    }
}
