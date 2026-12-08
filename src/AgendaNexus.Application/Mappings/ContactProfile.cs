using AgendaNexus.Application.DTOs;
using AgendaNexus.Domain.Common;
using AgendaNexus.Domain.Entities;
using AutoMapper;

namespace AgendaNexus.Application.Mappings;

public sealed class ContactProfile : Profile
{
    public ContactProfile()
    {
        CreateMap<Contact, ContactResponse>();
        CreateMap<ContactAuditLog, ContactAuditLogResponse>();
        CreateMap<ContactQueryParameters, ContactFilter>();
        CreateMap(typeof(PagedResult<>), typeof(PagedResult<>));
    }
}
