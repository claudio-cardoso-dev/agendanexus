using AgendaNexus.Application.Validators;
using AgendaNexus.Domain.Entities;
using AgendaNexus.Domain.Interfaces;
using FluentValidation;

namespace AgendaNexus.Application.Features.Contacts.Commands.UpdateContact;

public sealed class UpdateContactCommandValidator : AbstractValidator<UpdateContactCommand>
{
    public UpdateContactCommandValidator(IContactReadRepository readRepository)
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("O usuário autenticado é obrigatório.");

        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("O identificador do contato é obrigatório.");

        RuleFor(x => x.Name)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("O nome é obrigatório.")
            .Must(name => name.Trim().Length >= 3)
                .WithMessage("O nome deve possuir pelo menos 3 caracteres.")
            .Must(name => name.Trim().Length <= 150)
                .WithMessage("O nome deve possuir no máximo 150 caracteres.");

        RuleFor(x => x.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("O e-mail é obrigatório.")
            .Must(ValidationRules.IsValidEmail)
                .WithMessage("O e-mail informado não é válido.")
            .MustAsync(async (command, email, cancellationToken) =>
                !await readRepository.ExistsByEmailAsync(
                    command.UserId,
                    Contact.NormalizeEmail(email),
                    command.Id,
                    cancellationToken))
                .WithMessage("Já existe outro contato cadastrado com este e-mail.")
                .WithErrorCode("DuplicateEmail");

        RuleFor(x => x.Phone)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("O telefone é obrigatório.")
            .Must(ValidationRules.IsValidBrazilianPhone)
                .WithMessage("O telefone deve ser um número brasileiro válido com DDD (ex: (11) 98765-4321 ou (11) 3456-7890).")
            .MustAsync(async (command, phone, cancellationToken) =>
                !await readRepository.ExistsByPhoneAsync(
                    command.UserId,
                    Contact.NormalizePhone(phone),
                    command.Id,
                    cancellationToken))
                .WithMessage("Já existe outro contato cadastrado com este telefone.")
                .WithErrorCode("DuplicatePhone");
    }
}
