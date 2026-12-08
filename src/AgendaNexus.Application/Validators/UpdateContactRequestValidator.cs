using AgendaNexus.Application.DTOs;
using AgendaNexus.Domain.Entities;
using AgendaNexus.Domain.Interfaces;
using FluentValidation;

namespace AgendaNexus.Application.Validators;

public sealed class UpdateContactRequestValidator : AbstractValidator<UpdateContactRequest>
{
    public UpdateContactRequestValidator(IContactReadRepository readRepository)
    {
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
            .MustAsync(async (_, email, context, cancellationToken) =>
            {
                var userId = GetUserId(context);
                var contactId = GetContactId(context);
                return !await readRepository.ExistsByEmailAsync(
                    userId,
                    Contact.NormalizeEmail(email),
                    contactId,
                    cancellationToken);
            })
                .WithMessage("Já existe outro contato cadastrado com este e-mail.")
                .WithErrorCode("DuplicateEmail");

        RuleFor(x => x.Phone)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("O telefone é obrigatório.")
            .Must(ValidationRules.IsValidBrazilianPhone)
                .WithMessage("O telefone deve ser um número brasileiro válido com DDD (ex: (11) 98765-4321 ou (11) 3456-7890).")
            .MustAsync(async (_, phone, context, cancellationToken) =>
            {
                var userId = GetUserId(context);
                var contactId = GetContactId(context);
                return !await readRepository.ExistsByPhoneAsync(
                    userId,
                    Contact.NormalizePhone(phone),
                    contactId,
                    cancellationToken);
            })
                .WithMessage("Já existe outro contato cadastrado com este telefone.")
                .WithErrorCode("DuplicatePhone");
    }

    private static Guid GetUserId(ValidationContext<UpdateContactRequest> context)
    {
        if (context.RootContextData.TryGetValue(ValidationRules.UserIdContextKey, out var value)
            && value is Guid id)
        {
            return id;
        }

        return Guid.Empty;
    }

    private static Guid? GetContactId(ValidationContext<UpdateContactRequest> context)
    {
        if (context.RootContextData.TryGetValue(ValidationRules.ContactIdContextKey, out var value)
            && value is Guid id)
        {
            return id;
        }

        return null;
    }
}
