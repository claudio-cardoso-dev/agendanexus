using AgendaNexus.Application.DTOs;
using AgendaNexus.Application.Mappings;
using AgendaNexus.Application.Services;
using AgendaNexus.Application.Validators;
using AgendaNexus.Domain.Common;
using AgendaNexus.Domain.Entities;
using AgendaNexus.Domain.Exceptions;
using AgendaNexus.Domain.Interfaces;
using AutoMapper;
using FluentAssertions;
using FluentValidation;
using Moq;

namespace AgendaNexus.Tests.Application;

public sealed class ContactServiceTests
{
    private readonly Mock<IContactWriteRepository> _writeRepositoryMock = new();
    private readonly Mock<IContactReadRepository> _readRepositoryMock = new();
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
            _mapper,
            new CreateContactRequestValidator(_readRepositoryMock.Object),
            new UpdateContactRequestValidator(_readRepositoryMock.Object),
            new ContactQueryParametersValidator());
    }

    [Fact]
    public async Task CreateAsync_ShouldPersistWithEfCoreRepositoryAndReturnMappedResponse()
    {
        var request = new CreateContactRequest("Carlos Almeida", "Carlos@Example.com", "(11) 98888-7777");

        var response = await _service.CreateAsync(request);

        response.Id.Should().NotBeEmpty();
        response.Name.Should().Be("Carlos Almeida");
        response.Email.Should().Be("carlos@example.com");
        response.Phone.Should().Be("11988887777");
        response.IsActive.Should().BeTrue();

        _writeRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Contact>(), It.IsAny<CancellationToken>()), Times.Once);
        _writeRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ShouldThrowValidationException_WhenEmailAlreadyExists()
    {
        _readRepositoryMock
            .Setup(r => r.ExistsByEmailAsync("carlos@example.com", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var request = new CreateContactRequest("Carlos Almeida", "carlos@example.com", "(11) 98888-7777");

        var act = () => _service.CreateAsync(request);

        await act.Should().ThrowAsync<ValidationException>();
        _writeRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Contact>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldThrowNotFoundException_WhenContactDoesNotExist()
    {
        var id = Guid.NewGuid();
        _readRepositoryMock
            .Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Contact?)null);

        var act = () => _service.GetByIdAsync(id);

        await act.Should().ThrowAsync<NotFoundException>();
    }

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
        result.Items.Should().HaveCount(2);
        result.Items.Select(c => c.Name).Should().ContainInOrder("Ana Clara", "Bruno Lima");
    }

    [Fact]
    public async Task UpdateAsync_ShouldUpdateContactAndSaveChanges()
    {
        var existing = new Contact("Ana Clara", "ana@example.com", "11987654321");

        _writeRepositoryMock
            .Setup(r => r.GetByIdForUpdateAsync(existing.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        var request = new UpdateContactRequest("Ana Maria", "ana.maria@example.com", "(11) 98765-4321", false);

        var updated = await _service.UpdateAsync(existing.Id, request);

        updated.Name.Should().Be("Ana Maria");
        updated.Email.Should().Be("ana.maria@example.com");
        updated.IsActive.Should().BeFalse();
        updated.UpdatedAt.Should().NotBeNull();

        _writeRepositoryMock.Verify(r => r.Update(existing), Times.Once);
        _writeRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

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
}
