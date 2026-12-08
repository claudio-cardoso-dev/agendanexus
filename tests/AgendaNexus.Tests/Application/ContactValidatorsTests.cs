using AgendaNexus.Application.DTOs;
using AgendaNexus.Application.Validators;
using AgendaNexus.Domain.Interfaces;
using FluentAssertions;
using FluentValidation;
using Moq;

namespace AgendaNexus.Tests.Application;

public sealed class ContactValidatorsTests
{
    private static readonly Guid OwnerUserId = Guid.NewGuid();
    private readonly Mock<IContactReadRepository> _readRepositoryMock = new();

    private static ValidationContext<CreateContactRequest> CreateContext(CreateContactRequest request, Guid? userId = null)
    {
        var context = new ValidationContext<CreateContactRequest>(request);
        context.RootContextData[ValidationRules.UserIdContextKey] = userId ?? OwnerUserId;
        return context;
    }

    private static ValidationContext<UpdateContactRequest> UpdateContext(UpdateContactRequest request, Guid contactId, Guid? userId = null)
    {
        var context = new ValidationContext<UpdateContactRequest>(request);
        context.RootContextData[ValidationRules.UserIdContextKey] = userId ?? OwnerUserId;
        context.RootContextData[ValidationRules.ContactIdContextKey] = contactId;
        return context;
    }

    // --- CreateContactRequestValidator ---

    [Fact]
    public async Task CreateValidator_ShouldPass_WhenRequestIsValidAndUniqueForUser()
    {
        _readRepositoryMock
            .Setup(r => r.ExistsByEmailAsync(OwnerUserId, "maria@example.com", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _readRepositoryMock
            .Setup(r => r.ExistsByPhoneAsync(OwnerUserId, "11987654321", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var validator = new CreateContactRequestValidator(_readRepositoryMock.Object);
        var request = new CreateContactRequest("Maria Silva", "Maria@Example.com", "(11) 98765-4321");

        var result = await validator.ValidateAsync(CreateContext(request));

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("Ab")]
    [InlineData("  Ab  ")]
    public async Task CreateValidator_ShouldFail_WhenNameHasLessThanThreeCharacters(string invalidName)
    {
        var validator = new CreateContactRequestValidator(_readRepositoryMock.Object);
        var request = new CreateContactRequest(invalidName, "maria@example.com", "(11) 98765-4321");

        var result = await validator.ValidateAsync(CreateContext(request));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateContactRequest.Name));
    }

    [Fact]
    public async Task CreateValidator_ShouldFail_WhenNameExceedsMaxLength()
    {
        var validator = new CreateContactRequestValidator(_readRepositoryMock.Object);
        var request = new CreateContactRequest(new string('A', 151), "maria@example.com", "(11) 98765-4321");

        var result = await validator.ValidateAsync(CreateContext(request));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateContactRequest.Name));
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalido")]
    [InlineData("maria@")]
    [InlineData("maria@dominio")]
    [InlineData("maria@.com")]
    [InlineData("@dominio.com")]
    public async Task CreateValidator_ShouldFail_WhenEmailIsInvalid(string invalidEmail)
    {
        var validator = new CreateContactRequestValidator(_readRepositoryMock.Object);
        var request = new CreateContactRequest("Maria Silva", invalidEmail, "(11) 98765-4321");

        var result = await validator.ValidateAsync(CreateContext(request));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateContactRequest.Email));
    }

    [Fact]
    public async Task CreateValidator_ShouldFail_WhenEmailExceeds254Characters()
    {
        var validator = new CreateContactRequestValidator(_readRepositoryMock.Object);
        var longEmail = $"{new string('a', 245)}@example.com";
        var request = new CreateContactRequest("Maria Silva", longEmail, "(11) 98765-4321");

        var result = await validator.ValidateAsync(CreateContext(request));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateContactRequest.Email));
    }

    [Theory]
    [InlineData("(11) 98765-4321")]
    [InlineData("+55 (21) 99876-5432")]
    [InlineData("31987654321")]
    [InlineData("(11) 3456-7890")]
    [InlineData("4132221100")]
    [InlineData("+55 85 98123-4567")]
    public async Task CreateValidator_ShouldAccept_ValidBrazilianPhones(string validPhone)
    {
        var validator = new CreateContactRequestValidator(_readRepositoryMock.Object);
        var request = new CreateContactRequest("Maria Silva", "maria@example.com", validPhone);

        var result = await validator.ValidateAsync(CreateContext(request));

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("12345")]
    [InlineData("(00) 98765-4321")]
    [InlineData("(20) 98765-4321")]
    [InlineData("(11) 88765-4321")]
    [InlineData("(11) 99999-9999")]
    [InlineData("(11) 98765-abcd")]
    [InlineData("(11) 1234-5678")]
    public async Task CreateValidator_ShouldReject_InvalidBrazilianPhones(string invalidPhone)
    {
        var validator = new CreateContactRequestValidator(_readRepositoryMock.Object);
        var request = new CreateContactRequest("Maria Silva", "maria@example.com", invalidPhone);

        var result = await validator.ValidateAsync(CreateContext(request));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateContactRequest.Phone));
    }

    [Fact]
    public async Task CreateValidator_ShouldFail_WhenEmailOrPhoneAlreadyExistsForSameUser()
    {
        _readRepositoryMock
            .Setup(r => r.ExistsByEmailAsync(OwnerUserId, "maria@example.com", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _readRepositoryMock
            .Setup(r => r.ExistsByPhoneAsync(OwnerUserId, "11987654321", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var validator = new CreateContactRequestValidator(_readRepositoryMock.Object);
        var request = new CreateContactRequest("Maria Silva", "maria@example.com", "(11) 98765-4321");

        var result = await validator.ValidateAsync(CreateContext(request));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateContactRequest.Email) && e.ErrorCode == "DuplicateEmail");
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateContactRequest.Phone) && e.ErrorCode == "DuplicatePhone");
    }

    // --- UpdateContactRequestValidator ---

    [Fact]
    public async Task UpdateValidator_ShouldPassUserAndContactIdToExcludeOwnRecordFromDuplicateCheck()
    {
        var contactId = Guid.NewGuid();
        _readRepositoryMock
            .Setup(r => r.ExistsByEmailAsync(OwnerUserId, "maria@example.com", contactId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _readRepositoryMock
            .Setup(r => r.ExistsByPhoneAsync(OwnerUserId, "11987654321", contactId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var validator = new UpdateContactRequestValidator(_readRepositoryMock.Object);
        var request = new UpdateContactRequest("Maria Silva", "maria@example.com", "(11) 98765-4321", true);

        var result = await validator.ValidateAsync(UpdateContext(request, contactId));

        result.IsValid.Should().BeTrue();
        _readRepositoryMock.Verify(r => r.ExistsByEmailAsync(OwnerUserId, "maria@example.com", contactId, It.IsAny<CancellationToken>()), Times.Once);
        _readRepositoryMock.Verify(r => r.ExistsByPhoneAsync(OwnerUserId, "11987654321", contactId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateValidator_ShouldFail_WhenNameEmailAndPhoneAreInvalid()
    {
        var validator = new UpdateContactRequestValidator(_readRepositoryMock.Object);
        var request = new UpdateContactRequest("Ab", "invalido", "(00) 1234-5678", true);

        var result = await validator.ValidateAsync(UpdateContext(request, Guid.NewGuid()));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(UpdateContactRequest.Name));
        result.Errors.Should().Contain(e => e.PropertyName == nameof(UpdateContactRequest.Email));
        result.Errors.Should().Contain(e => e.PropertyName == nameof(UpdateContactRequest.Phone));
    }

    [Fact]
    public async Task UpdateValidator_ShouldFail_WhenEmailOrPhoneBelongsToAnotherContactOfSameUser()
    {
        var contactId = Guid.NewGuid();
        _readRepositoryMock
            .Setup(r => r.ExistsByEmailAsync(OwnerUserId, "duplicado@example.com", contactId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _readRepositoryMock
            .Setup(r => r.ExistsByPhoneAsync(OwnerUserId, "21987654321", contactId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var validator = new UpdateContactRequestValidator(_readRepositoryMock.Object);
        var request = new UpdateContactRequest("Maria Silva", "duplicado@example.com", "(21) 98765-4321", true);

        var result = await validator.ValidateAsync(UpdateContext(request, contactId));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(UpdateContactRequest.Email) && e.ErrorCode == "DuplicateEmail");
        result.Errors.Should().Contain(e => e.PropertyName == nameof(UpdateContactRequest.Phone) && e.ErrorCode == "DuplicatePhone");
    }

    // --- ContactQueryParametersValidator ---

    [Theory]
    [InlineData(1, 10, "name")]
    [InlineData(2, 50, "email")]
    [InlineData(1, 100, "createdAt")]
    [InlineData(1, 1, "updatedAt")]
    [InlineData(3, 25, "isActive")]
    [InlineData(1, 10, null)]
    public void QueryParametersValidator_ShouldPass_WhenParametersAreValid(int pageNumber, int pageSize, string? sortBy)
    {
        var validator = new ContactQueryParametersValidator();
        var parameters = new ContactQueryParameters
        {
            PageNumber = pageNumber,
            PageSize = pageSize,
            SortBy = sortBy
        };

        var result = validator.Validate(parameters);

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0, 10, "name", nameof(ContactQueryParameters.PageNumber))]
    [InlineData(-1, 10, "name", nameof(ContactQueryParameters.PageNumber))]
    [InlineData(1, 0, "name", nameof(ContactQueryParameters.PageSize))]
    [InlineData(1, 101, "name", nameof(ContactQueryParameters.PageSize))]
    [InlineData(1, 10, "password", nameof(ContactQueryParameters.SortBy))]
    [InlineData(1, 10, "name; DROP TABLE contacts", nameof(ContactQueryParameters.SortBy))]
    public void QueryParametersValidator_ShouldFail_WhenParametersAreInvalid(
        int pageNumber,
        int pageSize,
        string sortBy,
        string expectedProperty)
    {
        var validator = new ContactQueryParametersValidator();
        var parameters = new ContactQueryParameters
        {
            PageNumber = pageNumber,
            PageSize = pageSize,
            SortBy = sortBy
        };

        var result = validator.Validate(parameters);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == expectedProperty);
    }

    [Fact]
    public void QueryParametersValidator_ShouldFail_WhenSelectedIdsContainGuidEmpty()
    {
        var validator = new ContactQueryParametersValidator();
        var parameters = new ContactQueryParameters
        {
            Ids = [Guid.NewGuid(), Guid.Empty]
        };

        var result = validator.Validate(parameters);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(ContactQueryParameters.Ids));
    }

    // --- BulkContactsRequestValidator ---

    [Fact]
    public void BulkValidator_ShouldPass_WhenIdsAreValid()
    {
        var validator = new BulkContactsRequestValidator();
        var result = validator.Validate(new BulkContactsRequest([Guid.NewGuid(), Guid.NewGuid()]));
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void BulkValidator_ShouldFail_WhenIdsIsEmpty()
    {
        var validator = new BulkContactsRequestValidator();
        var result = validator.Validate(new BulkContactsRequest(Array.Empty<Guid>()));
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void BulkValidator_ShouldFail_WhenIdsContainsGuidEmpty()
    {
        var validator = new BulkContactsRequestValidator();
        var result = validator.Validate(new BulkContactsRequest([Guid.NewGuid(), Guid.Empty]));
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void BulkValidator_ShouldFail_WhenIdsExceedsMaxBatchSize()
    {
        var validator = new BulkContactsRequestValidator();
        var ids = Enumerable.Range(0, BulkContactsRequestValidator.MaxBatchSize + 1)
            .Select(_ => Guid.NewGuid())
            .ToList();

        var result = validator.Validate(new BulkContactsRequest(ids));
        result.IsValid.Should().BeFalse();
    }
}
