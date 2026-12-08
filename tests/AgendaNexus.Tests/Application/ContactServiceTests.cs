using AgendaNexus.Application.DTOs;
using AgendaNexus.Application.Interfaces;
using AgendaNexus.Application.Mappings;
using AgendaNexus.Application.Services;
using AgendaNexus.Application.Validators;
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

public sealed class ContactServiceTests
{
    private static readonly Guid OwnerUserId = Guid.NewGuid();
    private readonly Mock<IContactWriteRepository> _writeRepositoryMock = new();
    private readonly Mock<IContactReadRepository> _readRepositoryMock = new();
    private readonly IContactExporter _exporter = new ContactExporter();
    private readonly IMapper _mapper;
    private readonly ContactService _service;

    public ContactServiceTests()
    {
        var mapperConfig = new MapperConfiguration(cfg => cfg.AddProfile<ContactProfile>());
        mapperConfig.AssertConfigurationIsValid();
        _mapper = mapperConfig.CreateMapper();

        _service = new ContactService(
            _writeRepositoryMock.Object,
            _readRepositoryMock.Object,
            _exporter,
            _mapper,
            new CreateContactRequestValidator(_readRepositoryMock.Object),
            new UpdateContactRequestValidator(_readRepositoryMock.Object),
            new ContactQueryParametersValidator(),
            new BulkContactsRequestValidator());
    }

    [Fact]
    public async Task GetPagedAsync_ShouldReturnMappedPagedResult_FromDapperReadRepository()
    {
        var contacts = new List<Contact>
        {
            new(OwnerUserId, "Ana Clara", "ana@example.com", "11987654321"),
            new(OwnerUserId, "Bruno Lima", "bruno@example.com", "21987654321")
        };

        _readRepositoryMock
            .Setup(r => r.GetPagedAsync(OwnerUserId, It.IsAny<ContactFilter>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<Contact>
            {
                Items = contacts,
                PageNumber = 1,
                PageSize = 10,
                TotalCount = 2
            });

        var result = await _service.GetPagedAsync(OwnerUserId, new ContactQueryParameters { PageNumber = 1, PageSize = 10 });

        result.TotalCount.Should().Be(2);
        result.Items.Select(c => c.Name).Should().ContainInOrder("Ana Clara", "Bruno Lima");
    }

    [Fact]
    public async Task GetPagedAsync_ShouldThrowValidationException_WhenQueryParametersAreInvalid()
    {
        var invalidParams = new ContactQueryParameters { PageNumber = 0, PageSize = 200, SortBy = "invalid" };

        var act = () => _service.GetPagedAsync(OwnerUserId, invalidParams);

        await act.Should().ThrowAsync<ValidationException>();
        _readRepositoryMock.Verify(
            r => r.GetPagedAsync(It.IsAny<Guid>(), It.IsAny<ContactFilter>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnMappedContact_WhenContactExistsForUser()
    {
        var contact = new Contact(OwnerUserId, "Ana Clara", "ana@example.com", "(11) 98765-4321");

        _readRepositoryMock
            .Setup(r => r.GetByIdAsync(OwnerUserId, contact.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(contact);

        var result = await _service.GetByIdAsync(OwnerUserId, contact.Id);

        result.Id.Should().Be(contact.Id);
        result.Name.Should().Be("Ana Clara");
    }

    [Fact]
    public async Task GetByIdAsync_ShouldThrowNotFoundException_WhenContactBelongsToAnotherUser()
    {
        var contactId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();

        var act = () => _service.GetByIdAsync(otherUserId, contactId);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task CreateAsync_ShouldPersistWithEfCoreRepositoryAndReturnMappedResponse()
    {
        var request = new CreateContactRequest("Carlos Almeida", "Carlos@Example.com", "(11) 98888-7777", HasWhatsApp: true);

        var response = await _service.CreateAsync(OwnerUserId, request);

        response.Id.Should().NotBeEmpty();
        response.Name.Should().Be("Carlos Almeida");
        response.Email.Should().Be("carlos@example.com");
        response.HasWhatsApp.Should().BeTrue();

        _writeRepositoryMock.Verify(
            r => r.AddAsync(It.Is<Contact>(c => c.UserId == OwnerUserId), It.IsAny<CancellationToken>()),
            Times.Once);
        _writeRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ShouldThrowValidationException_WhenEmailAlreadyExistsForSameUser()
    {
        _readRepositoryMock
            .Setup(r => r.ExistsByEmailAsync(OwnerUserId, "carlos@example.com", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var request = new CreateContactRequest("Carlos Almeida", "carlos@example.com", "(11) 98888-7777");

        var act = () => _service.CreateAsync(OwnerUserId, request);

        var ex = await act.Should().ThrowAsync<ValidationException>();
        ex.Which.Errors.Should().ContainSingle(e => e.ErrorCode == "DuplicateEmail");
    }

    [Fact]
    public async Task CreateAsync_ShouldThrowValidationException_WhenPhoneAlreadyExistsForSameUser()
    {
        _readRepositoryMock
            .Setup(r => r.ExistsByPhoneAsync(OwnerUserId, "11988887777", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var request = new CreateContactRequest("Carlos Almeida", "carlos@example.com", "+55 (11) 98888-7777");

        var act = () => _service.CreateAsync(OwnerUserId, request);

        var ex = await act.Should().ThrowAsync<ValidationException>();
        ex.Which.Errors.Should().ContainSingle(e => e.ErrorCode == "DuplicatePhone");
    }

    [Fact]
    public async Task UpdateAsync_ShouldUpdateContactAndSaveChanges()
    {
        var existing = new Contact(OwnerUserId, "Ana Clara", "ana@example.com", "11987654321");

        _writeRepositoryMock
            .Setup(r => r.GetByIdForUpdateAsync(OwnerUserId, existing.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        var request = new UpdateContactRequest("Ana Maria", "ana.maria@example.com", "(11) 98765-4321", false, true);

        var updated = await _service.UpdateAsync(OwnerUserId, existing.Id, request);

        updated.Name.Should().Be("Ana Maria");
        updated.IsActive.Should().BeFalse();
        updated.HasWhatsApp.Should().BeTrue();
        _writeRepositoryMock.Verify(r => r.Update(existing), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_ShouldThrowNotFoundException_WhenContactDoesNotExistForUser()
    {
        var act = () => _service.UpdateAsync(
            OwnerUserId,
            Guid.NewGuid(),
            new UpdateContactRequest("Ana Maria", "ana@example.com", "(11) 98765-4321", true));

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task ActivateDeactivateAndDeleteAsync_ShouldScopeByUserId()
    {
        var existing = new Contact(OwnerUserId, "Ana Clara", "ana@example.com", "11987654321");
        _writeRepositoryMock
            .Setup(r => r.GetByIdForUpdateAsync(OwnerUserId, existing.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        await _service.DeactivateAsync(OwnerUserId, existing.Id);
        existing.IsActive.Should().BeFalse();

        await _service.ActivateAsync(OwnerUserId, existing.Id);
        existing.IsActive.Should().BeTrue();

        await _service.DeleteAsync(OwnerUserId, existing.Id);
        _writeRepositoryMock.Verify(r => r.Delete(existing), Times.Once);
    }

    [Fact]
    public async Task BulkOperations_ShouldScopeByUserIdAndSaveOnce()
    {
        var c1 = new Contact(OwnerUserId, "Ana Clara", "ana@example.com", "11987654321");
        var c2 = new Contact(OwnerUserId, "Bruno Lima", "bruno@example.com", "21987654321");

        _writeRepositoryMock
            .Setup(r => r.GetByIdsForUpdateAsync(OwnerUserId, It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([c1, c2]);

        var deactivated = await _service.BulkDeactivateAsync(OwnerUserId, new BulkContactsRequest([c1.Id, c2.Id]));
        deactivated.AffectedCount.Should().Be(2);
        c1.IsActive.Should().BeFalse();

        var activated = await _service.BulkActivateAsync(OwnerUserId, new BulkContactsRequest([c1.Id, c2.Id]));
        activated.AffectedCount.Should().Be(2);
        c1.IsActive.Should().BeTrue();

        var deleted = await _service.BulkDeleteAsync(OwnerUserId, new BulkContactsRequest([c1.Id, c2.Id]));
        deleted.AffectedCount.Should().Be(2);
    }

    [Fact]
    public async Task ExportToCsvAndExcelAsync_ShouldScopeByUserId()
    {
        var contact = new Contact(OwnerUserId, "Maria Silva", "maria@example.com", "11987654321");
        _readRepositoryMock
            .Setup(r => r.GetAllAsync(OwnerUserId, It.IsAny<ContactFilter>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([contact]);

        var csv = await _service.ExportToCsvAsync(OwnerUserId, new ContactQueryParameters { Ids = [contact.Id] });
        var excel = await _service.ExportToExcelAsync(OwnerUserId, new ContactQueryParameters());

        csv.FileName.Should().EndWith(".csv");
        excel.FileName.Should().EndWith(".xlsx");
    }
}
