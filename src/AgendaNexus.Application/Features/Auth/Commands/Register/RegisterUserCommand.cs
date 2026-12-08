using AgendaNexus.Application.DTOs;
using AgendaNexus.Application.Interfaces;
using AgendaNexus.Application.Validators;
using AgendaNexus.Domain.Entities;
using AgendaNexus.Domain.Interfaces;
using FluentValidation;
using MediatR;

namespace AgendaNexus.Application.Features.Auth.Commands.Register;

public sealed record RegisterUserCommand(string Name, string Email, string Password) : IRequest<AuthResponse>;

public sealed class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserCommandValidator(IUserRepository userRepository)
    {
        RuleFor(x => x.Name)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("O nome é obrigatório.")
            .Must(n => n.Trim().Length >= 3).WithMessage("O nome deve possuir pelo menos 3 caracteres.")
            .Must(n => n.Trim().Length <= 150).WithMessage("O nome deve possuir no máximo 150 caracteres.");

        RuleFor(x => x.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("O e-mail é obrigatório.")
            .Must(ValidationRules.IsValidEmail).WithMessage("O e-mail informado não é válido.")
            .MustAsync(async (email, cancellationToken) =>
                !await userRepository.ExistsByEmailAsync(Contact.NormalizeEmail(email), cancellationToken))
                .WithMessage("Já existe uma conta cadastrada com este e-mail.")
                .WithErrorCode("DuplicateEmail");

        RuleFor(x => x.Password)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("A senha é obrigatória.")
            .MinimumLength(6).WithMessage("A senha deve possuir pelo menos 6 caracteres.")
            .MaximumLength(100).WithMessage("A senha deve possuir no máximo 100 caracteres.");
    }
}

public sealed class RegisterUserCommandHandler : IRequestHandler<RegisterUserCommand, AuthResponse>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;

    public RegisterUserCommandHandler(
        IUserRepository userRepository,
        IPasswordHasherService passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
    }

    public async Task<AuthResponse> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        var user = new User(request.Name, request.Email, "User");
        user.SetPasswordHash(_passwordHasher.HashPassword(user, request.Password));

        await _userRepository.AddAsync(user, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        var (token, expiresAt) = _jwtTokenGenerator.GenerateToken(user);

        return new AuthResponse(
            token,
            expiresAt,
            new UserProfileResponse(user.Id, user.Name, user.Email, user.Role));
    }
}
