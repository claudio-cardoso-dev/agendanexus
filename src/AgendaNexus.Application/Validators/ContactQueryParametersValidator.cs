using AgendaNexus.Application.DTOs;
using FluentValidation;

namespace AgendaNexus.Application.Validators;

public sealed class ContactQueryParametersValidator : AbstractValidator<ContactQueryParameters>
{
    public ContactQueryParametersValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1)
            .WithMessage("O número da página deve ser maior ou igual a 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("O tamanho da página deve estar entre 1 e 100.");

        RuleFor(x => x.SortBy)
            .Must(sortBy => string.IsNullOrWhiteSpace(sortBy) || ValidationRules.AllowedSortFields.Contains(sortBy))
            .WithMessage("Campo de ordenação inválido. Valores permitidos: name, email, createdAt, updatedAt, isActive.");

        When(x => x.Ids is { Count: > 0 }, () =>
        {
            RuleFor(x => x.Ids!)
                .Must(ids => ids.Count <= BulkContactsRequestValidator.MaxBatchSize)
                .WithMessage($"É possível filtrar no máximo {BulkContactsRequestValidator.MaxBatchSize} contatos selecionados por vez.")
                .Must(ids => ids.All(id => id != Guid.Empty))
                .WithMessage("A lista de identificadores selecionados contém valores inválidos.");
        });
    }
}
