using AgendaNexus.Application.DTOs;
using AgendaNexus.Domain.Entities;
using AgendaNexus.Domain.Interfaces;
using AutoMapper;
using MediatR;

namespace AgendaNexus.Application.Features.Contacts.Commands.CreateContact;

public sealed class CreateContactCommandHandler : IRequestHandler<CreateContactCommand, ContactResponse>
{
    private readonly IContactWriteRepository _writeRepository;
    private readonly IMapper _mapper;

    public CreateContactCommandHandler(IContactWriteRepository writeRepository, IMapper mapper)
    {
        _writeRepository = writeRepository;
        _mapper = mapper;
    }

    public async Task<ContactResponse> Handle(CreateContactCommand request, CancellationToken cancellationToken)
    {
        var contact = new Contact(request.Name, request.Email, request.Phone, request.HasWhatsApp);

        await _writeRepository.AddAsync(contact, cancellationToken);
        await _writeRepository.SaveChangesAsync(cancellationToken);

        return _mapper.Map<ContactResponse>(contact);
    }
}
