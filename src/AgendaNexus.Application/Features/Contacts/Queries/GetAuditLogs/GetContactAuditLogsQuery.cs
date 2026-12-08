using AgendaNexus.Application.DTOs;
using AgendaNexus.Domain.Interfaces;
using AutoMapper;
using MediatR;

namespace AgendaNexus.Application.Features.Contacts.Queries.GetAuditLogs;

public sealed record GetContactAuditLogsQuery(Guid UserId, int Limit = 30) : IRequest<IReadOnlyCollection<ContactAuditLogResponse>>;

public sealed class GetContactAuditLogsQueryHandler
    : IRequestHandler<GetContactAuditLogsQuery, IReadOnlyCollection<ContactAuditLogResponse>>
{
    private readonly IContactAuditReadRepository _auditReadRepository;
    private readonly IMapper _mapper;

    public GetContactAuditLogsQueryHandler(IContactAuditReadRepository auditReadRepository, IMapper mapper)
    {
        _auditReadRepository = auditReadRepository;
        _mapper = mapper;
    }

    public async Task<IReadOnlyCollection<ContactAuditLogResponse>> Handle(
        GetContactAuditLogsQuery request,
        CancellationToken cancellationToken)
    {
        var clampedLimit = Math.Clamp(request.Limit, 1, 200);
        var logs = await _auditReadRepository.GetRecentAsync(request.UserId, clampedLimit, cancellationToken);
        return _mapper.Map<IReadOnlyCollection<ContactAuditLogResponse>>(logs);
    }
}
