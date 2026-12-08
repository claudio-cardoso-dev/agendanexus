using AgendaNexus.Application.DTOs;
using AgendaNexus.Application.Validators;
using AgendaNexus.Domain.Common;
using AgendaNexus.Domain.Interfaces;
using AutoMapper;
using FluentValidation;
using MediatR;

namespace AgendaNexus.Application.Features.Contacts.Queries.GetContactsPaged;

public sealed record GetContactsPagedQuery(Guid UserId, ContactQueryParameters Parameters) : IRequest<PagedResult<ContactResponse>>;

public sealed class GetContactsPagedQueryValidator : AbstractValidator<GetContactsPagedQuery>
{
    public GetContactsPagedQueryValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Parameters)
            .NotNull()
            .SetValidator(new ContactQueryParametersValidator());
    }
}

public sealed class GetContactsPagedQueryHandler : IRequestHandler<GetContactsPagedQuery, PagedResult<ContactResponse>>
{
    private readonly IContactReadRepository _readRepository;
    private readonly IMapper _mapper;

    public GetContactsPagedQueryHandler(IContactReadRepository readRepository, IMapper mapper)
    {
        _readRepository = readRepository;
        _mapper = mapper;
    }

    public async Task<PagedResult<ContactResponse>> Handle(
        GetContactsPagedQuery request,
        CancellationToken cancellationToken)
    {
        var filter = _mapper.Map<ContactFilter>(request.Parameters);
        var paged = await _readRepository.GetPagedAsync(request.UserId, filter, cancellationToken);
        return _mapper.Map<PagedResult<ContactResponse>>(paged);
    }
}
