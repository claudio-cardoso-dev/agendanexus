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

    // --- GetPagedAsync ---

    [Fact]
    public async Task GetPagedAsync_ShouldReturnMappedPagedResult_FromDapperReadRepository()
    {
        var contacts = new List<Contact>
        {
            new("Ana Clara", "ana@example.com", "11987654321"),
            new("Bruno Lima", "bruno@example.com", "21987654321")
        };

        _readRepositoryMock
            .Setup(r => r.GetPagedAsync(It.IsAny<ContactFilter>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<Contact>
            {
                Items = contacts,
                PageNumber = 1,
                PageSize = 10,
                TotalCount = 2
            });

        var result = await _service.GetPagedAsync(new ContactQueryParameters { PageNumber = 1, PageSize = 10 });

        result.TotalCount.Should().Be(2);
        result.TotalPages.Should().Be(1);
        result.HasPreviousPage.Should().BeFalse();
        result.HasNextPage.Should().BeFalse();
        result.Items.Should().HaveCount(2);
        result.Items.Select(c => c.Name).Should().ContainInOrder("Ana Clara", "Bruno Lima");
    }

    [Fact]
    public async Task GetPagedAsync_ShouldThrowValidationException_WhenQueryParametersAreInvalid()
    {
        var invalidParams = new ContactQueryParameters { PageNumber = 0, PageSize = 200, SortBy = "invalid" };

        var act = () => _service.GetPagedAsync(invalidParams);

        await act.Should().ThrowAsync<ValidationException>();
        _readRepositoryMock.Verify(
            r => r.GetPagedAsync(It.IsAny<ContactFilter>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // --- GetByIdAsync ---

    [Fact]
    public async Task GetByIdAsync_ShouldReturnMappedContact_WhenContactExists()
    {
        var contact = new Contact("Ana Clara", "ana@example.com", "(11) 98765-4321");

        _readRepositoryMock
            .Setup(r => r.GetByIdAsync(contact.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(contact);

        var result = await _service.GetByIdAsync(contact.Id);

        result.Id.Should().Be(contact.Id);
        result.Name.Should().Be("Ana Clara");
        result.Email.Should().Be("ana@example.com");
        result.Phone.Should().Be("11987654321");
        result.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task GetByIdAsync_ShouldThrowNotFoundException_WhenContactDoesNotExist()
    {
        var id = Guid.NewGuid();
        _readRepositoryMock
            .Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Contact?)null);

        var act = () => _service.GetByIdAsync(id);

        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage($"*{id}*");
    }

    // --- CreateAsync ---

    [Fact]
    public async Task CreateAsync_ShouldPersistWithEfCoreRepositoryAndReturnMappedResponse()
    {
        var request = new CreateContactRequest("Carlos Almeida", "Carlos@Example.com", "(11) 98888-7777", HasWhatsApp: true);

        var response = await _service.CreateAsync(request);

        response.Id.Should().NotBeEmpty();
        response.Name.Should().Be("Carlos Almeida");
        response.Email.Should().Be("carlos@example.com");
        response.Phone.Should().Be("11988887777");
        response.IsActive.Should().BeTrue();
        response.HasWhatsApp.Should().BeTrue();
        response.UpdatedAt.Should().BeNull();

        _writeRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Contact>(), It.IsAny<CancellationToken>()), Times.Once);
        _writeRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ShouldThrowValidationException_WhenFieldsAreInvalid()
    {
        var request = new CreateContactRequest("Ab", "email-invalido", "123");

        var act = () => _service.CreateAsync(request);

        var ex = await act.Should().ThrowAsync<ValidationException>();
        ex.Which.Errors.Should().Contain(e => e.PropertyName == nameof(CreateContactRequest.Name));
        ex.Which.Errors.Should().Contain(e => e.PropertyName == nameof(CreateContactRequest.Email));
        ex.Which.Errors.Should().Contain(e => e.PropertyName == nameof(CreateContactRequest.Phone));

        _writeRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Contact>(), It.IsAny<CancellationToken>()), Times.Never);
        _writeRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_ShouldThrowValidationException_WhenEmailAlreadyExists()
    {
        _readRepositoryMock
            .Setup(r => r.ExistsByEmailAsync("carlos@example.com", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var request = new CreateContactRequest("Carlos Almeida", "carlos@example.com", "(11) 98888-7777");

        var act = () => _service.CreateAsync(request);

        var ex = await act.Should().ThrowAsync<ValidationException>();
        ex.Which.Errors.Should().ContainSingle(e => e.ErrorCode == "DuplicateEmail");

        _writeRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Contact>(), It.IsAny<CancellationToken>()), Times.Never);
        _writeRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_ShouldThrowValidationException_WhenPhoneAlreadyExists()
    {
        _readRepositoryMock
            .Setup(r => r.ExistsByPhoneAsync("11988887777", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var request = new CreateContactRequest("Carlos Almeida", "carlos@example.com", "+55 (11) 98888-7777");

        var act = () => _service.CreateAsync(request);

        var ex = await act.Should().ThrowAsync<ValidationException>();
        ex.Which.Errors.Should().ContainSingle(e => e.ErrorCode == "DuplicatePhone");

        _writeRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Contact>(), It.IsAny<CancellationToken>()), Times.Never);
        _writeRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    // --- UpdateAsync ---

    [Fact]
    public async Task UpdateAsync_ShouldUpdateContactAndSaveChanges()
    {
        var existing = new Contact("Ana Clara", "ana@example.com", "11987654321");

        _writeRepositoryMock
            .Setup(r => r.GetByIdForUpdateAsync(existing.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        var request = new UpdateContactRequest("Ana Maria", "ana.maria@example.com", "(11) 98765-4321", false, true);

        var updated = await _service.UpdateAsync(existing.Id, request);

        updated.Name.Should().Be("Ana Maria");
        updated.Email.Should().Be("ana.maria@example.com");
        updated.Phone.Should().Be("11987654321");
        updated.IsActive.Should().BeFalse();
        updated.HasWhatsApp.Should().BeTrue();
        updated.UpdatedAt.Should().NotBeNull();

        _writeRepositoryMock.Verify(r => r.Update(existing), Times.Once);
        _writeRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_ShouldThrowNotFoundException_WhenContactDoesNotExist()
    {
        var id = Guid.NewGuid();
        _writeRepositoryMock
            .Setup(r => r.GetByIdForUpdateAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Contact?)null);

        var request = new UpdateContactRequest("Ana Maria", "ana@example.com", "(11) 98765-4321", true);

        var act = () => _service.UpdateAsync(id, request);

        await act.Should().ThrowAsync<NotFoundException>();
        _writeRepositoryMock.Verify(r => r.Update(It.IsAny<Contact>()), Times.Never);
        _writeRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_ShouldThrowValidationException_WhenEmailBelongsToAnotherContact()
    {
        var existing = new Contact("Ana Clara", "ana@example.com", "11987654321");

        _writeRepositoryMock
            .Setup(r => r.GetByIdForUpdateAsync(existing.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        _readRepositoryMock
            .Setup(r => r.ExistsByEmailAsync("outro@example.com", existing.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var request = new UpdateContactRequest("Ana Clara", "outro@example.com", "(11) 98765-4321", true);

        var act = () => _service.UpdateAsync(existing.Id, request);

        var ex = await act.Should().ThrowAsync<ValidationException>();
        ex.Which.Errors.Should().ContainSingle(e => e.ErrorCode == "DuplicateEmail");
        _writeRepositoryMock.Verify(r => r.Update(It.IsAny<Contact>()), Times.Never);
        _writeRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_ShouldThrowValidationException_WhenPhoneBelongsToAnotherContact()
    {
        var existing = new Contact("Ana Clara", "ana@example.com", "11987654321");

        _writeRepositoryMock
            .Setup(r => r.GetByIdForUpdateAsync(existing.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        _readRepositoryMock
            .Setup(r => r.ExistsByPhoneAsync("21999887766", existing.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var request = new UpdateContactRequest("Ana Clara", "ana@example.com", "(21) 99988-7766", true);

        var act = () => _service.UpdateAsync(existing.Id, request);

        var ex = await act.Should().ThrowAsync<ValidationException>();
        ex.Which.Errors.Should().ContainSingle(e => e.ErrorCode == "DuplicatePhone");
        _writeRepositoryMock.Verify(r => r.Update(It.IsAny<Contact>()), Times.Never);
        _writeRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_ShouldThrowValidationException_WhenFieldsAreInvalid()
    {
        var existing = new Contact("Ana Clara", "ana@example.com", "11987654321");

        _writeRepositoryMock
            .Setup(r => r.GetByIdForUpdateAsync(existing.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        var request = new UpdateContactRequest("Jo", "invalido", "000", true);

        var act = () => _service.UpdateAsync(existing.Id, request);

        await act.Should().ThrowAsync<ValidationException>();
        _writeRepositoryMock.Verify(r => r.Update(It.IsAny<Contact>()), Times.Never);
    }

    // --- ActivateAsync ---

    [Fact]
    public async Task ActivateAsync_ShouldActivateContactAndSaveChanges()
    {
        var existing = new Contact("Ana Clara", "ana@example.com", "11987654321");
        existing.Deactivate();

        _writeRepositoryMock
            .Setup(r => r.GetByIdForUpdateAsync(existing.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        await _service.ActivateAsync(existing.Id);

        existing.IsActive.Should().BeTrue();
        _writeRepositoryMock.Verify(r => r.Update(existing), Times.Once);
        _writeRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ActivateAsync_ShouldThrowNotFoundException_WhenContactDoesNotExist()
    {
        var id = Guid.NewGuid();
        _writeRepositoryMock
            .Setup(r => r.GetByIdForUpdateAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Contact?)null);

        var act = () => _service.ActivateAsync(id);

        await act.Should().ThrowAsync<NotFoundException>();
        _writeRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    // --- DeactivateAsync ---

    [Fact]
    public async Task DeactivateAsync_ShouldDeactivateContactAndSaveChanges()
    {
        var existing = new Contact("Ana Clara", "ana@example.com", "11987654321");

        _writeRepositoryMock
            .Setup(r => r.GetByIdForUpdateAsync(existing.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        await _service.DeactivateAsync(existing.Id);

        existing.IsActive.Should().BeFalse();
        existing.UpdatedAt.Should().NotBeNull();
        _writeRepositoryMock.Verify(r => r.Update(existing), Times.Once);
        _writeRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeactivateAsync_ShouldThrowNotFoundException_WhenContactDoesNotExist()
    {
        var id = Guid.NewGuid();
        _writeRepositoryMock
            .Setup(r => r.GetByIdForUpdateAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Contact?)null);

        var act = () => _service.DeactivateAsync(id);

        await act.Should().ThrowAsync<NotFoundException>();
        _writeRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    // --- DeleteAsync ---

    [Fact]
    public async Task DeleteAsync_ShouldRemoveContactAndSaveChanges()
    {
        var existing = new Contact("Ana Clara", "ana@example.com", "11987654321");

        _writeRepositoryMock
            .Setup(r => r.GetByIdForUpdateAsync(existing.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        await _service.DeleteAsync(existing.Id);

        _writeRepositoryMock.Verify(r => r.Delete(existing), Times.Once);
        _writeRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_ShouldThrowNotFoundException_WhenContactDoesNotExist()
    {
        var id = Guid.NewGuid();
        _writeRepositoryMock
            .Setup(r => r.GetByIdForUpdateAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Contact?)null);

        var act = () => _service.DeleteAsync(id);

        await act.Should().ThrowAsync<NotFoundException>();
        _writeRepositoryMock.Verify(r => r.Delete(It.IsAny<Contact>()), Times.Never);
        _writeRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    // --- ExportToCsvAsync & ExportToExcelAsync ---

    [Fact]
    public async Task ExportToCsvAsync_ShouldQueryAllFilteredContactsAndReturnCsvFile()
    {
        var contacts = new List<Contact>
        {
            new("Maria Silva", "maria@example.com", "11987654321")
        };

        _readRepositoryMock
            .Setup(r => r.GetAllAsync(It.IsAny<ContactFilter>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(contacts);

        var file = await _service.ExportToCsvAsync(new ContactQueryParameters { Search = "Maria" });

        file.ContentType.Should().Be("text/csv; charset=utf-8");
        file.FileName.Should().EndWith(".csv");
        file.Content.Should().NotBeEmpty();
        _readRepositoryMock.Verify(r => r.GetAllAsync(It.IsAny<ContactFilter>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExportToCsvAsync_ShouldForwardSelectedIdsToRepository_WhenIdsAreProvided()
    {
        var contact = new Contact("Maria Silva", "maria@example.com", "11987654321");

        _readRepositoryMock
            .Setup(r => r.GetAllAsync(
                It.Is<ContactFilter>(f => f.Ids != null && f.Ids.SequenceEqual(new[] { contact.Id })),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([contact]);

        var file = await _service.ExportToCsvAsync(new ContactQueryParameters { Ids = [contact.Id] });

        file.Content.Should().NotBeEmpty();
        _readRepositoryMock.Verify(
            r => r.GetAllAsync(
                It.Is<ContactFilter>(f => f.Ids != null && f.Ids.Count == 1 && f.Ids.Contains(contact.Id)),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ExportToExcelAsync_ShouldQueryAllFilteredContactsAndReturnXlsxFile()
    {
        var contacts = new List<Contact>
        {
            new("João Pereira", "joao@example.com", "2134567890")
        };

        _readRepositoryMock
            .Setup(r => r.GetAllAsync(It.IsAny<ContactFilter>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(contacts);

        var file = await _service.ExportToExcelAsync(new ContactQueryParameters { IsActive = true });

        file.ContentType.Should().Be("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        file.FileName.Should().EndWith(".xlsx");
        file.Content.Should().NotBeEmpty();
        _readRepositoryMock.Verify(r => r.GetAllAsync(It.IsAny<ContactFilter>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExportToCsvAsync_ShouldThrowValidationException_WhenSortByIsInvalid()
    {
        var act = () => _service.ExportToCsvAsync(new ContactQueryParameters { SortBy = "invalid" });

        await act.Should().ThrowAsync<ValidationException>();
        _readRepositoryMock.Verify(r => r.GetAllAsync(It.IsAny<ContactFilter>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // --- Bulk Operations ---

    [Fact]
    public async Task BulkActivateAsync_ShouldActivateAllFoundContactsInSingleSave()
    {
        var c1 = new Contact("Ana Clara", "ana@example.com", "11987654321");
        var c2 = new Contact("Bruno Lima", "bruno@example.com", "21987654321");
        c1.Deactivate();
        c2.Deactivate();

        _writeRepositoryMock
            .Setup(r => r.GetByIdsForUpdateAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([c1, c2]);

        var result = await _service.BulkActivateAsync(new BulkContactsRequest([c1.Id, c2.Id, c1.Id]));

        result.AffectedCount.Should().Be(2);
        c1.IsActive.Should().BeTrue();
        c2.IsActive.Should().BeTrue();
        _writeRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task BulkDeactivateAsync_ShouldDeactivateAllFoundContactsInSingleSave()
    {
        var c1 = new Contact("Ana Clara", "ana@example.com", "11987654321");
        var c2 = new Contact("Bruno Lima", "bruno@example.com", "21987654321");

        _writeRepositoryMock
            .Setup(r => r.GetByIdsForUpdateAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([c1, c2]);

        var result = await _service.BulkDeactivateAsync(new BulkContactsRequest([c1.Id, c2.Id]));

        result.AffectedCount.Should().Be(2);
        c1.IsActive.Should().BeFalse();
        c2.IsActive.Should().BeFalse();
        _writeRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task BulkDeleteAsync_ShouldDeleteRangeAndSaveChanges()
    {
        var c1 = new Contact("Ana Clara", "ana@example.com", "11987654321");
        var c2 = new Contact("Bruno Lima", "bruno@example.com", "21987654321");

        _writeRepositoryMock
            .Setup(r => r.GetByIdsForUpdateAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([c1, c2]);

        var result = await _service.BulkDeleteAsync(new BulkContactsRequest([c1.Id, c2.Id]));

        result.AffectedCount.Should().Be(2);
        _writeRepositoryMock.Verify(r => r.DeleteRange(It.Is<IEnumerable<Contact>>(list => list.Count() == 2)), Times.Once);
        _writeRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task BulkDeleteAsync_ShouldThrowNotFoundException_WhenNoContactsMatchIds()
    {
        _writeRepositoryMock
            .Setup(r => r.GetByIdsForUpdateAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Contact>());

        var act = () => _service.BulkDeleteAsync(new BulkContactsRequest([Guid.NewGuid()]));

        await act.Should().ThrowAsync<NotFoundException>();
        _writeRepositoryMock.Verify(r => r.DeleteRange(It.IsAny<IEnumerable<Contact>>()), Times.Never);
        _writeRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task BulkActivateAsync_ShouldThrowValidationException_WhenIdsListIsEmpty()
    {
        var act = () => _service.BulkActivateAsync(new BulkContactsRequest(Array.Empty<Guid>()));

        await act.Should().ThrowAsync<ValidationException>();
        _writeRepositoryMock.Verify(
            r => r.GetByIdsForUpdateAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
