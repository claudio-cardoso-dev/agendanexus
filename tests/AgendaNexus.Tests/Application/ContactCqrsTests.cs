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

        var command = new CreateContactCommand("Ab", "invalido", "123");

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
    public async Task ValidationBehavior_ShouldInvokeNextHandlerAndPublishEvent_WhenCommandIsValid()
    {
        var validator = new CreateContactCommandValidator(_readRepositoryMock.Object);
        var behavior = new ValidationBehavior<CreateContactCommand, ContactResponse>([validator]);
        var handler = new CreateContactCommandHandler(
            _writeRepositoryMock.Object,
            _eventPublisherMock.Object,
            _mapper);

        var command = new CreateContactCommand("Maria Silva", "maria@example.com", "(11) 98765-4321", true);

        var result = await behavior.Handle(
            command,
            () => handler.Handle(command, CancellationToken.None),
            CancellationToken.None);

        result.Name.Should().Be("Maria Silva");
        result.Email.Should().Be("maria@example.com");
        result.HasWhatsApp.Should().BeTrue();
        _writeRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Contact>(), It.IsAny<CancellationToken>()), Times.Once);
        _writeRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _eventPublisherMock.Verify(
            p => p.PublishAsync(
                It.Is<ContactIntegrationEvent>(e => e.EventType == "ContactCreated" && e.ContactEmail == "maria@example.com"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateContactCommandHandler_ShouldUpdateExistingContactAndPublishEvent()
    {
        var contact = new Contact("Ana Clara", "ana@example.com", "11987654321");
        _writeRepositoryMock
            .Setup(r => r.GetByIdForUpdateAsync(contact.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(contact);

        var handler = new UpdateContactCommandHandler(
            _writeRepositoryMock.Object,
            _eventPublisherMock.Object,
            _mapper);
        var updated = await handler.Handle(
            new UpdateContactCommand(contact.Id, "Ana Souza", "ana.souza@example.com", "(11) 98765-4321", true, true),
            CancellationToken.None);

        updated.Name.Should().Be("Ana Souza");
        updated.HasWhatsApp.Should().BeTrue();
        _writeRepositoryMock.Verify(r => r.Update(contact), Times.Once);
        _eventPublisherMock.Verify(
            p => p.PublishAsync(
                It.Is<ContactIntegrationEvent>(e => e.EventType == "ContactUpdated" && e.ContactId == contact.Id),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateContactCommandValidator_ShouldExcludeOwnContactIdFromDuplicateCheck()
    {
        var id = Guid.NewGuid();
        _readRepositoryMock
            .Setup(r => r.ExistsByEmailAsync("ana@example.com", id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var validator = new UpdateContactCommandValidator(_readRepositoryMock.Object);
        var result = await validator.ValidateAsync(
            new UpdateContactCommand(id, "Ana Clara", "ana@example.com", "(11) 98765-4321"));

        result.IsValid.Should().BeTrue();
        _readRepositoryMock.Verify(r => r.ExistsByEmailAsync("ana@example.com", id, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetContactsPagedQueryHandler_ShouldQueryDapperReadRepository()
    {
        var contacts = new List<Contact> { new("Maria Silva", "maria@example.com", "11987654321") };
        _readRepositoryMock
            .Setup(r => r.GetPagedAsync(It.IsAny<ContactFilter>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<Contact>
            {
                Items = contacts,
                PageNumber = 1,
                PageSize = 10,
                TotalCount = 1
            });

        var handler = new GetContactsPagedQueryHandler(_readRepositoryMock.Object, _mapper);
        var result = await handler.Handle(new GetContactsPagedQuery(new ContactQueryParameters()), CancellationToken.None);

        result.TotalCount.Should().Be(1);
        result.Items.Should().ContainSingle(c => c.Name == "Maria Silva");
    }

    [Fact]
    public async Task GetContactByIdQueryHandler_ShouldThrowNotFoundException_WhenMissing()
    {
        var handler = new GetContactByIdQueryHandler(_readRepositoryMock.Object, _mapper);
        var act = () => handler.Handle(new GetContactByIdQuery(Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task StatusDeleteAndBulkHandlers_ShouldExecuteAndPublishEvents()
    {
        var contact = new Contact("Carlos Lima", "carlos@example.com", "11987654321");
        _writeRepositoryMock
            .Setup(r => r.GetByIdForUpdateAsync(contact.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(contact);
        _writeRepositoryMock
            .Setup(r => r.GetByIdsForUpdateAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([contact]);

        await new DeactivateContactCommandHandler(_writeRepositoryMock.Object, _eventPublisherMock.Object)
            .Handle(new DeactivateContactCommand(contact.Id), CancellationToken.None);
        contact.IsActive.Should().BeFalse();

        await new ActivateContactCommandHandler(_writeRepositoryMock.Object, _eventPublisherMock.Object)
            .Handle(new ActivateContactCommand(contact.Id), CancellationToken.None);
        contact.IsActive.Should().BeTrue();

        var bulkResult = await new BulkDeleteContactsCommandHandler(_writeRepositoryMock.Object, _eventPublisherMock.Object)
            .Handle(new BulkDeleteContactsCommand([contact.Id]), CancellationToken.None);
        bulkResult.AffectedCount.Should().Be(1);

        _eventPublisherMock.Verify(
            p => p.PublishAsync(It.Is<ContactIntegrationEvent>(e => e.EventType == "ContactDeactivated"), It.IsAny<CancellationToken>()),
            Times.Once);
        _eventPublisherMock.Verify(
            p => p.PublishAsync(It.Is<ContactIntegrationEvent>(e => e.EventType == "ContactActivated"), It.IsAny<CancellationToken>()),
            Times.Once);
        _eventPublisherMock.Verify(
            p => p.PublishAsync(It.Is<ContactIntegrationEvent>(e => e.EventType == "ContactDeleted"), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetContactAuditLogsQueryHandler_ShouldReturnMappedAuditLogsAndClampLimit()
    {
        var log = new ContactAuditLog(
            Guid.NewGuid(),
            "ContactCreated",
            "Maria Silva",
            "maria@example.com",
            "11987654321",
            DateTime.UtcNow);

        _auditReadRepositoryMock
            .Setup(r => r.GetRecentAsync(200, It.IsAny<CancellationToken>()))
            .ReturnsAsync([log]);

        var handler = new GetContactAuditLogsQueryHandler(_auditReadRepositoryMock.Object, _mapper);
        var result = await handler.Handle(new GetContactAuditLogsQuery(999), CancellationToken.None);

        result.Should().ContainSingle(r => r.EventType == "ContactCreated" && r.ContactName == "Maria Silva");
    }

    [Fact]
    public async Task ExportQueries_ShouldGenerateCsvAndExcelFiles()
    {
        var contact = new Contact("Maria Silva", "maria@example.com", "11987654321", true);
        _readRepositoryMock
            .Setup(r => r.GetAllAsync(It.IsAny<ContactFilter>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([contact]);

        var exporter = new ContactExporter();
        var csv = await new ExportContactsCsvQueryHandler(_readRepositoryMock.Object, exporter, _mapper)
            .Handle(new ExportContactsCsvQuery(new ContactQueryParameters()), CancellationToken.None);
        var excel = await new ExportContactsExcelQueryHandler(_readRepositoryMock.Object, exporter, _mapper)
            .Handle(new ExportContactsExcelQuery(new ContactQueryParameters()), CancellationToken.None);

        csv.FileName.Should().EndWith(".csv");
        excel.FileName.Should().EndWith(".xlsx");
    }
}
