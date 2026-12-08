using System.IdentityModel.Tokens.Jwt;
using AgendaNexus.Application.Features.Auth.Commands.Login;
using AgendaNexus.Application.Features.Auth.Commands.Register;
using AgendaNexus.Domain.Entities;
using AgendaNexus.Domain.Exceptions;
using AgendaNexus.Domain.Interfaces;
using AgendaNexus.Infrastructure.Security;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Moq;

namespace AgendaNexus.Tests.Application;

public sealed class AuthHandlersAndSecurityTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock = new();
    private readonly PasswordHasherService _passwordHasher = new();
    private readonly JwtTokenGenerator _jwtGenerator = new(Options.Create(new JwtSettings
    {
        SecretKey = "UnitTest_Jwt_Secret_Key_With_More_Than_32_Characters!",
        Issuer = "AgendaNexus.Tests",
        Audience = "AgendaNexus.TestClients",
        ExpirationMinutes = 60
    }));

    [Fact]
    public async Task RegisterUserCommandHandler_ShouldHashPasswordPersistUserAndReturnValidJwt()
    {
        var handler = new RegisterUserCommandHandler(_userRepositoryMock.Object, _passwordHasher, _jwtGenerator);
        var command = new RegisterUserCommand("Maria Silva", "Maria@Example.com", "Senha@123");

        var response = await handler.Handle(command, CancellationToken.None);

        response.AccessToken.Should().NotBeNullOrWhiteSpace();
        response.ExpiresAt.Should().BeAfter(DateTime.UtcNow);
        response.User.Name.Should().Be("Maria Silva");
        response.User.Email.Should().Be("maria@example.com");
        response.User.Role.Should().Be("User");

        var parsedToken = new JwtSecurityTokenHandler().ReadJwtToken(response.AccessToken);
        parsedToken.Issuer.Should().Be("AgendaNexus.Tests");
        parsedToken.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Email && c.Value == "maria@example.com");

        _userRepositoryMock.Verify(
            r => r.AddAsync(It.Is<User>(u => u.PasswordHash != "Senha@123" && !string.IsNullOrEmpty(u.PasswordHash)), It.IsAny<CancellationToken>()),
            Times.Once);
        _userRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RegisterUserCommandValidator_ShouldFail_WhenEmailAlreadyExistsOrPasswordIsShort()
    {
        _userRepositoryMock
            .Setup(r => r.ExistsByEmailAsync("maria@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var validator = new RegisterUserCommandValidator(_userRepositoryMock.Object);
        var result = await validator.ValidateAsync(new RegisterUserCommand("Ab", "maria@example.com", "123"));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(RegisterUserCommand.Name));
        result.Errors.Should().Contain(e => e.PropertyName == nameof(RegisterUserCommand.Email) && e.ErrorCode == "DuplicateEmail");
        result.Errors.Should().Contain(e => e.PropertyName == nameof(RegisterUserCommand.Password));
    }

    [Fact]
    public async Task LoginUserCommandHandler_ShouldReturnJwt_WhenCredentialsAreValid()
    {
        var user = new User("Admin", "admin@agendanexus.com", "Admin");
        user.SetPasswordHash(_passwordHasher.HashPassword(user, "Admin@123"));

        _userRepositoryMock
            .Setup(r => r.GetByEmailAsync("admin@agendanexus.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var handler = new LoginUserCommandHandler(_userRepositoryMock.Object, _passwordHasher, _jwtGenerator);
        var response = await handler.Handle(new LoginUserCommand("ADMIN@agendanexus.com", "Admin@123"), CancellationToken.None);

        response.AccessToken.Should().NotBeNullOrWhiteSpace();
        response.User.Email.Should().Be("admin@agendanexus.com");
        response.User.Role.Should().Be("Admin");
    }

    [Fact]
    public async Task LoginUserCommandHandler_ShouldThrowUnauthorizedException_WhenPasswordIsWrong()
    {
        var user = new User("Admin", "admin@agendanexus.com", "Admin");
        user.SetPasswordHash(_passwordHasher.HashPassword(user, "Admin@123"));

        _userRepositoryMock
            .Setup(r => r.GetByEmailAsync("admin@agendanexus.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var handler = new LoginUserCommandHandler(_userRepositoryMock.Object, _passwordHasher, _jwtGenerator);
        var act = () => handler.Handle(new LoginUserCommand("admin@agendanexus.com", "SenhaErrada"), CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedException>();
    }
}
