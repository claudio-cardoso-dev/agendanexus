using AgendaNexus.Application.DTOs;
using AgendaNexus.Application.Interfaces;
using AgendaNexus.Application.Validators;
using AgendaNexus.Domain.Entities;
using AgendaNexus.Domain.Exceptions;
using AgendaNexus.Domain.Interfaces;
using FluentValidation;
using MediatR;

namespace AgendaNexus.Application.Features.Auth.Commands.Login;

public sealed record LoginUserCommand(string Email, string Password) : IRequest<AuthResponse>;

public sealed class LoginUserCommandValidator : AbstractValidator<LoginUserCommand>
{
    public LoginUserCommandValidator()
    {
        RuleFor(x => x.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("O e-mail é obrigatório.")
            .Must(ValidationRules.IsValidEmail).WithMessage("O e-mail informado não é válido.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("A senha é obrigatória.");
    }
}

public sealed class LoginUserCommandHandler : IRequestHandler<LoginUserCommand, AuthResponse>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;

    public LoginUserCommandHandler(
        IUserRepository userRepository,
        IPasswordHasherService passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
    }

    public async Task<AuthResponse> Handle(LoginUserCommand request, CancellationToken cancellationToken)
    {
        var normalizedEmail = Contact.NormalizeEmail(request.Email);
        var user = await _userRepository.GetByEmailAsync(normalizedEmail, cancellationToken);

        if (user is null || !_passwordHasher.VerifyPassword(user, user.PasswordHash, request.Password))
        {
            throw new UnauthorizedException("E-mail ou senha inválidos.");
        }

        var (token, expiresAt) = _jwtTokenGenerator.GenerateToken(user);

        return new AuthResponse(
            token,
            expiresAt,
            new UserProfileResponse(user.Id, user.Name, user.Email, user.Role));
    }
}
