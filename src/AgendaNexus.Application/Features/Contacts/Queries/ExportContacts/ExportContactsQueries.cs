using AgendaNexus.Application.DTOs;
using AgendaNexus.Application.Interfaces;
using AgendaNexus.Application.Validators;
using AgendaNexus.Domain.Common;
using AgendaNexus.Domain.Interfaces;
using AutoMapper;
using FluentValidation;
using MediatR;

namespace AgendaNexus.Application.Features.Contacts.Queries.ExportContacts;

public sealed record ExportContactsCsvQuery(Guid UserId, ContactQueryParameters Parameters) : IRequest<ExportFileResult>;
public sealed record ExportContactsExcelQuery(Guid UserId, ContactQueryParameters Parameters) : IRequest<ExportFileResult>;

public sealed class ExportContactsCsvQueryValidator : AbstractValidator<ExportContactsCsvQuery>
{
    public ExportContactsCsvQueryValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Parameters)
            .NotNull()
            .SetValidator(new ContactQueryParametersValidator());
    }
}

public sealed class ExportContactsExcelQueryValidator : AbstractValidator<ExportContactsExcelQuery>
{
    public ExportContactsExcelQueryValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Parameters)
            .NotNull()
            .SetValidator(new ContactQueryParametersValidator());
    }
}

public sealed class ExportContactsCsvQueryHandler : IRequestHandler<ExportContactsCsvQuery, ExportFileResult>
{
    private readonly IContactReadRepository _readRepository;
    private readonly IContactExporter _exporter;
    private readonly IMapper _mapper;

    public ExportContactsCsvQueryHandler(
        IContactReadRepository readRepository,
        IContactExporter exporter,
        IMapper mapper)
    {
        _readRepository = readRepository;
        _exporter = exporter;
        _mapper = mapper;
    }

    public async Task<ExportFileResult> Handle(ExportContactsCsvQuery request, CancellationToken cancellationToken)
    {
        var filter = _mapper.Map<ContactFilter>(request.Parameters);
        var contacts = await _readRepository.GetAllAsync(request.UserId, filter, cancellationToken);
        return _exporter.ExportToCsv(contacts);
    }
}

public sealed class ExportContactsExcelQueryHandler : IRequestHandler<ExportContactsExcelQuery, ExportFileResult>
{
    private readonly IContactReadRepository _readRepository;
    private readonly IContactExporter _exporter;
    private readonly IMapper _mapper;

    public ExportContactsExcelQueryHandler(
        IContactReadRepository readRepository,
        IContactExporter exporter,
        IMapper mapper)
    {
        _readRepository = readRepository;
        _exporter = exporter;
        _mapper = mapper;
    }

    public async Task<ExportFileResult> Handle(ExportContactsExcelQuery request, CancellationToken cancellationToken)
    {
        var filter = _mapper.Map<ContactFilter>(request.Parameters);
        var contacts = await _readRepository.GetAllAsync(request.UserId, filter, cancellationToken);
        return _exporter.ExportToExcel(contacts);
    }
}
