using AgendaNexus.Application.DTOs;
using FluentValidation;

namespace AgendaNexus.Application.Validators;

public sealed class BulkContactsRequestValidator : AbstractValidator<BulkContactsRequest>
{
    public const int MaxBatchSize = 500;

    public BulkContactsRequestValidator()
    {
        RuleFor(x => x.Ids)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("A lista de identificadores é obrigatória.")
            .Must(ids => ids.Count > 0)
                .WithMessage("Informe pelo menos um contato para a operação em lote.")
            .Must(ids => ids.Count <= MaxBatchSize)
                .WithMessage($"A operação em lote suporta no máximo {MaxBatchSize} contatos por requisição.")
            .Must(ids => ids.All(id => id != Guid.Empty))
                .WithMessage("A lista contém identificadores de contato inválidos.");
    }
}
