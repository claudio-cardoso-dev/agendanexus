using AgendaNexus.Application.Common.Behaviors;
using AgendaNexus.Application.DTOs;
using AgendaNexus.Application.Features.Contacts.Commands.BulkOperations;
using AgendaNexus.Application.Features.Contacts.Commands.CreateContact;
using AgendaNexus.Application.Features.Contacts.Commands.StatusAndDelete;
using AgendaNexus.Application.Features.Contacts.Commands.UpdateContact;
using AgendaNexus.Application.Features.Contacts.Queries.ExportContacts;
using AgendaNexus.Application.Features.Contacts.Queries.GetAuditLogs;
using AgendaNexus.Application.Features.Contacts.Queries.GetContactById;
using AgendaNexus.Application.Features.Contacts.Queries.GetContactsPaged;
using AgendaNexus.Application.Interfaces;
using AgendaNexus.Application.Mappings;
using AgendaNexus.Domain.Common;
using AgendaNexus.Domain.Entities;
using AgendaNexus.Domain.Exceptions;
using AgendaNexus.Domain.Interfaces;
using AgendaNexus.Infrastructure.Exports;
using AutoMapper;
using FluentAssertions;
using FluentValidation;
using Moq;

namespace AgendaNexus.Tests.Application;

public sealed class ContactCqrsTests
{
    private static readonly Guid UserA = Guid.NewGuid();
    private static readonly Guid UserB = Guid.NewGuid();

    private readonly Mock<IContactWriteRepository> _writeRepositoryMock = new();
    private readonly Mock<IContactReadRepository> _readRepositoryMock = new();
    private readonly Mock<IContactAuditReadRepository> _auditReadRepositoryMock = new();
    private readonly Mock<IContactEventPublisher> _eventPublisherMock = new();
    private readonly IMapper _mapper;

    public ContactCqrsTests()
    {
        var mapperConfig = new MapperConfiguration(cfg => cfg.AddProfile<ContactProfile>());
        _mapper = mapperConfig.CreateMapper();
    }

    [Fact]
    public async Task ValidationBehavior_ShouldThrowValidationException_AndBlockHandler_WhenCommandIsInvalid()
    {
        var validator = new CreateContactCommandValidator(_readRepositoryMock.Object);
        var behavior = new ValidationBehavior<CreateContactCommand, ContactResponse>([validator]);
        var handlerCalled = false;

        var command = new CreateContactCommand(UserA, "Ab", "invalido", "123");

        var act = () => behavior.Handle(
            command,
            () =>
            {
                handlerCalled = true;
                return Task.FromResult(default(ContactResponse)!);
            },
            CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
        handlerCalled.Should().BeFalse();
    }

    [Fact]
    public async Task ValidationBehavior_ShouldInvokeNextHandlerAndPublishEventWithUserId_WhenCommandIsValid()
    {
        var validator = new CreateContactCommandValidator(_readRepositoryMock.Object);
        var behavior = new ValidationBehavior<CreateContactCommand, ContactResponse>([validator]);
        var handler = new CreateContactCommandHandler(
            _writeRepositoryMock.Object,
            _eventPublisherMock.Object,
            _mapper);

        var command = new CreateContactCommand(UserA, "Maria Silva", "maria@example.com", "(11) 98765-4321", true);

        var result = await behavior.Handle(
            command,
            () => handler.Handle(command, CancellationToken.None),
            CancellationToken.None);

        result.Name.Should().Be("Maria Silva");
        result.HasWhatsApp.Should().BeTrue();
        _writeRepositoryMock.Verify(
            r => r.AddAsync(It.Is<Contact>(c => c.UserId == UserA), It.IsAny<CancellationToken>()),
            Times.Once);
        _eventPublisherMock.Verify(
            p => p.PublishAsync(
                It.Is<ContactIntegrationEvent>(e => e.EventType == "ContactCreated" && e.UserId == UserA),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CreateContactCommandValidator_ShouldAllowSameEmailAndPhoneForDifferentUsers()
    {
        _readRepositoryMock
            .Setup(r => r.ExistsByEmailAsync(UserA, "maria@example.com", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _readRepositoryMock
            .Setup(r => r.ExistsByEmailAsync(UserB, "maria@example.com", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var validator = new CreateContactCommandValidator(_readRepositoryMock.Object);

        var resultUserA = await validator.ValidateAsync(
            new CreateContactCommand(UserA, "Maria Silva", "maria@example.com", "(11) 98765-4321"));
        var resultUserB = await validator.ValidateAsync(
            new CreateContactCommand(UserB, "Maria Silva", "maria@example.com", "(11) 98765-4321"));

        resultUserA.IsValid.Should().BeFalse();
        resultUserB.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task UpdateContactCommandHandler_ShouldThrowNotFound_WhenAnotherUserTriesToUpdateContact()
    {
        var contactOfUserA = new Contact(UserA, "Ana Clara", "ana@example.com", "11987654321");
        _writeRepositoryMock
            .Setup(r => r.GetByIdForUpdateAsync(UserA, contactOfUserA.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(contactOfUserA);

        var handler = new UpdateContactCommandHandler(
            _writeRepositoryMock.Object,
            _eventPublisherMock.Object,
            _mapper);

        var act = () => handler.Handle(
            new UpdateContactCommand(UserB, contactOfUserA.Id, "Hack", "hack@example.com", "(11) 98765-4321"),
            CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        _writeRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateContactCommandHandler_ShouldUpdateExistingContactAndPublishEvent()
    {
        var contact = new Contact(UserA, "Ana Clara", "ana@example.com", "11987654321");
        _writeRepositoryMock
            .Setup(r => r.GetByIdForUpdateAsync(UserA, contact.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(contact);

        var handler = new UpdateContactCommandHandler(
            _writeRepositoryMock.Object,
            _eventPublisherMock.Object,
            _mapper);
        var updated = await handler.Handle(
            new UpdateContactCommand(UserA, contact.Id, "Ana Souza", "ana.souza@example.com", "(11) 98765-4321", true, true),
            CancellationToken.None);

        updated.Name.Should().Be("Ana Souza");
        updated.HasWhatsApp.Should().BeTrue();
        _eventPublisherMock.Verify(
            p => p.PublishAsync(
                It.Is<ContactIntegrationEvent>(e => e.EventType == "ContactUpdated" && e.UserId == UserA),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateContactCommandValidator_ShouldExcludeOwnContactIdFromDuplicateCheck()
    {
        var id = Guid.NewGuid();
        _readRepositoryMock
            .Setup(r => r.ExistsByEmailAsync(UserA, "ana@example.com", id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var validator = new UpdateContactCommandValidator(_readRepositoryMock.Object);
        var result = await validator.ValidateAsync(
            new UpdateContactCommand(UserA, id, "Ana Clara", "ana@example.com", "(11) 98765-4321"));

        result.IsValid.Should().BeTrue();
        _readRepositoryMock.Verify(r => r.ExistsByEmailAsync(UserA, "ana@example.com", id, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetContactsPagedQueryHandler_ShouldQueryOnlyAuthenticatedUsersContacts()
    {
        var contacts = new List<Contact> { new(UserA, "Maria Silva", "maria@example.com", "11987654321") };
        _readRepositoryMock
            .Setup(r => r.GetPagedAsync(UserA, It.IsAny<ContactFilter>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<Contact>
            {
                Items = contacts,
                PageNumber = 1,
                PageSize = 10,
                TotalCount = 1
            });

        var handler = new GetContactsPagedQueryHandler(_readRepositoryMock.Object, _mapper);
        var result = await handler.Handle(new GetContactsPagedQuery(UserA, new ContactQueryParameters()), CancellationToken.None);

        result.TotalCount.Should().Be(1);
        result.Items.Should().ContainSingle(c => c.Name == "Maria Silva");
    }

    [Fact]
    public async Task GetContactByIdQueryHandler_ShouldThrowNotFoundException_WhenMissingForUser()
    {
        var handler = new GetContactByIdQueryHandler(_readRepositoryMock.Object, _mapper);
        var act = () => handler.Handle(new GetContactByIdQuery(UserB, Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task StatusDeleteAndBulkHandlers_ShouldExecuteAndPublishEventsWithUserId()
    {
        var contact = new Contact(UserA, "Carlos Lima", "carlos@example.com", "11987654321");
        _writeRepositoryMock
            .Setup(r => r.GetByIdForUpdateAsync(UserA, contact.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(contact);
        _writeRepositoryMock
            .Setup(r => r.GetByIdsForUpdateAsync(UserA, It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([contact]);

        await new DeactivateContactCommandHandler(_writeRepositoryMock.Object, _eventPublisherMock.Object)
            .Handle(new DeactivateContactCommand(UserA, contact.Id), CancellationToken.None);
        contact.IsActive.Should().BeFalse();

        await new ActivateContactCommandHandler(_writeRepositoryMock.Object, _eventPublisherMock.Object)
            .Handle(new ActivateContactCommand(UserA, contact.Id), CancellationToken.None);
        contact.IsActive.Should().BeTrue();

        var bulkResult = await new BulkDeleteContactsCommandHandler(_writeRepositoryMock.Object, _eventPublisherMock.Object)
            .Handle(new BulkDeleteContactsCommand(UserA, [contact.Id]), CancellationToken.None);
        bulkResult.AffectedCount.Should().Be(1);

        _eventPublisherMock.Verify(
            p => p.PublishAsync(It.Is<ContactIntegrationEvent>(e => e.EventType == "ContactDeactivated" && e.UserId == UserA), It.IsAny<CancellationToken>()),
            Times.Once);
        _eventPublisherMock.Verify(
            p => p.PublishAsync(It.Is<ContactIntegrationEvent>(e => e.EventType == "ContactActivated" && e.UserId == UserA), It.IsAny<CancellationToken>()),
            Times.Once);
        _eventPublisherMock.Verify(
            p => p.PublishAsync(It.Is<ContactIntegrationEvent>(e => e.EventType == "ContactDeleted" && e.UserId == UserA), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetContactAuditLogsQueryHandler_ShouldReturnOnlyAuthenticatedUserLogs()
    {
        var log = new ContactAuditLog(
            UserA,
            Guid.NewGuid(),
            "ContactCreated",
            "Maria Silva",
            "maria@example.com",
            "11987654321",
            DateTime.UtcNow);

        _auditReadRepositoryMock
            .Setup(r => r.GetRecentAsync(UserA, 200, It.IsAny<CancellationToken>()))
            .ReturnsAsync([log]);

        var handler = new GetContactAuditLogsQueryHandler(_auditReadRepositoryMock.Object, _mapper);
        var result = await handler.Handle(new GetContactAuditLogsQuery(UserA, 999), CancellationToken.None);

        result.Should().ContainSingle(r => r.EventType == "ContactCreated" && r.ContactName == "Maria Silva");
    }

    [Fact]
    public async Task ExportQueries_ShouldGenerateCsvAndExcelFilesScopedByUserId()
    {
        var contact = new Contact(UserA, "Maria Silva", "maria@example.com", "11987654321", true);
        _readRepositoryMock
            .Setup(r => r.GetAllAsync(UserA, It.IsAny<ContactFilter>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([contact]);

        var exporter = new ContactExporter();
        var csv = await new ExportContactsCsvQueryHandler(_readRepositoryMock.Object, exporter, _mapper)
            .Handle(new ExportContactsCsvQuery(UserA, new ContactQueryParameters()), CancellationToken.None);
        var excel = await new ExportContactsExcelQueryHandler(_readRepositoryMock.Object, exporter, _mapper)
            .Handle(new ExportContactsExcelQuery(UserA, new ContactQueryParameters()), CancellationToken.None);

        csv.FileName.Should().EndWith(".csv");
        excel.FileName.Should().EndWith(".xlsx");
    }
}
