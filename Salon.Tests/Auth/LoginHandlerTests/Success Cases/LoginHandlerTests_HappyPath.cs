using FluentAssertions;
using Moq;
using Salon.Application.Auth;
using Salon.Application.Security;
using Salon.Application.UseCases.Auth;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;
using Salon.Tests.Helpers;

namespace Salon.Tests.Auth.LoginHandlerTests.Success_Cases
{
    public class LoginHandlerTests_HappyPath
    {
        private const string ValidPassword = "Password1!";

        private readonly Mock<IUserRepository> _userRepo = new();
        private readonly Mock<IPasswordHasher> _hasher = new();
        private readonly Mock<ITokenService> _tokenService = new();
        private readonly Mock<IRolePermissionStore> _permissions = new();
        private readonly Mock<IStaffRepository> _staff = new();
        private readonly LoginHandler _handler;

        public LoginHandlerTests_HappyPath()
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
        public async Task Handle_ValidCredentials_ReturnsCorrectRoleAndEmail()
        {
            var user = new UserBuilder()
                .WithEmail("owner@salon.co.za")
                .WithRole("Owner")
                .WithHashedPassword("hashed_pw")
                .Build();

            _userRepo.Setup(r => r.GetByEmailAsync("owner@salon.co.za")).ReturnsAsync(user);
            _hasher.Setup(h => h.Verify(ValidPassword, "hashed_pw")).Returns(true);

            var result = await _handler.Handle(new LoginCommand
            {
                Email = "owner@salon.co.za",
                Password = ValidPassword
            });

            result.Succeeded.Should().BeTrue();
            result.Response!.Role.Should().Be("Owner");
            result.Response.Email.Should().Be("owner@salon.co.za");
        }

        [Fact]
        public async Task Handle_ValidCredentials_ReturnsNonEmptyJwtToken()
        {
            var user = new UserBuilder()
                .WithEmail("owner@salon.co.za")
                .WithHashedPassword("hashed_pw")
                .Build();

            _userRepo.Setup(r => r.GetByEmailAsync("owner@salon.co.za")).ReturnsAsync(user);
            _hasher.Setup(h => h.Verify(ValidPassword, "hashed_pw")).Returns(true);

            var result = await _handler.Handle(new LoginCommand
            {
                Email = "owner@salon.co.za",
                Password = ValidPassword
            });

            result.Succeeded.Should().BeTrue();
            result.Response!.Token.Should().NotBeNullOrWhiteSpace();
            result.Response.RefreshToken.Should().NotBeNullOrWhiteSpace();
            result.Response.ExpiresAt.Should().BeAfter(DateTime.UtcNow);
        }

        [Fact]
        public async Task Handle_ValidLogin_SetsLastLoginAt()
        {
            var user = new UserBuilder()
                .WithEmail("owner@salon.co.za")
                .WithHashedPassword("hashed_pw")
                .Build();

            _userRepo.Setup(r => r.GetByEmailAsync("owner@salon.co.za")).ReturnsAsync(user);
            _hasher.Setup(h => h.Verify(ValidPassword, "hashed_pw")).Returns(true);

            await _handler.Handle(new LoginCommand
            {
                Email = "owner@salon.co.za",
                Password = ValidPassword
            });

            user.LastLoginAt.Should().NotBeNull();
            user.LastLoginAt.Should().BeCloseTo(DateTime.UtcNow, precision: TimeSpan.FromSeconds(5));
        }

        [Fact]
        public async Task Handle_ValidLogin_CallsSaveChangesAsync()
        {
            var user = new UserBuilder()
                .WithEmail("owner@salon.co.za")
                .WithHashedPassword("hashed_pw")
                .Build();

            _userRepo.Setup(r => r.GetByEmailAsync("owner@salon.co.za")).ReturnsAsync(user);
            _hasher.Setup(h => h.Verify(ValidPassword, "hashed_pw")).Returns(true);

            await _handler.Handle(new LoginCommand
            {
                Email = "owner@salon.co.za",
                Password = ValidPassword
            });

            _userRepo.Verify(r => r.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task Handle_AccountWithMustChangePassword_ReturnsFlagAsTrue()
        {
            var user = new UserBuilder()
                .WithEmail("newstaff@salon.co.za")
                .WithHashedPassword("temp_hash")
                .WithMustChangePassword(true)
                .Build();

            _userRepo.Setup(r => r.GetByEmailAsync("newstaff@salon.co.za")).ReturnsAsync(user);
            _hasher.Setup(h => h.Verify(ValidPassword, "temp_hash")).Returns(true);

            var result = await _handler.Handle(new LoginCommand
            {
                Email = "newstaff@salon.co.za",
                Password = ValidPassword
            });

            result.Succeeded.Should().BeTrue();
            result.Response!.MustChangePassword.Should().BeTrue();
        }
    }
}
