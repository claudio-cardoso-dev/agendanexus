using AgendaNexus.Application.DTOs;
using AgendaNexus.Domain.Entities;
using AgendaNexus.Domain.Exceptions;
using AgendaNexus.Domain.Interfaces;
using AutoMapper;
using MediatR;

namespace AgendaNexus.Application.Features.Contacts.Queries.GetContactById;

public sealed record GetContactByIdQuery(Guid UserId, Guid Id) : IRequest<ContactResponse>;

public sealed class GetContactByIdQueryHandler : IRequestHandler<GetContactByIdQuery, ContactResponse>
{
    private readonly IContactReadRepository _readRepository;
    private readonly IMapper _mapper;

    public GetContactByIdQueryHandler(IContactReadRepository readRepository, IMapper mapper)
    {
        _readRepository = readRepository;
        _mapper = mapper;
    }

    public async Task<ContactResponse> Handle(GetContactByIdQuery request, CancellationToken cancellationToken)
    {
        var contact = await _readRepository.GetByIdAsync(request.UserId, request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Contact), request.Id);

        return _mapper.Map<ContactResponse>(contact);
    }
}
