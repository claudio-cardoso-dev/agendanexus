using AgendaNexus.Application.DTOs;
using AgendaNexus.Application.Validators;
using AgendaNexus.Domain.Interfaces;
using FluentAssertions;
using FluentValidation;
using Moq;

namespace AgendaNexus.Tests.Application;

public sealed class ContactValidatorsTests
{
    private readonly Mock<IContactReadRepository> _readRepositoryMock = new();

    [Fact]
    public async Task CreateValidator_ShouldPass_WhenRequestIsValidAndUnique()
    {
        _readRepositoryMock
            .Setup(r => r.ExistsByEmailAsync("maria@example.com", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _readRepositoryMock
            .Setup(r => r.ExistsByPhoneAsync("11987654321", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var validator = new CreateContactRequestValidator(_readRepositoryMock.Object);
        var request = new CreateContactRequest("Maria Silva", "Maria@Example.com", "(11) 98765-4321");

        var result = await validator.ValidateAsync(request);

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

        var result = await validator.ValidateAsync(request);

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

        var result = await validator.ValidateAsync(request);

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

        var result = await validator.ValidateAsync(request);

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

        var result = await validator.ValidateAsync(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateContactRequest.Phone));
    }

    [Fact]
    public async Task CreateValidator_ShouldFail_WhenEmailOrPhoneAlreadyExists()
    {
        _readRepositoryMock
            .Setup(r => r.ExistsByEmailAsync("maria@example.com", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _readRepositoryMock
            .Setup(r => r.ExistsByPhoneAsync("11987654321", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var validator = new CreateContactRequestValidator(_readRepositoryMock.Object);
        var request = new CreateContactRequest("Maria Silva", "maria@example.com", "(11) 98765-4321");

        var result = await validator.ValidateAsync(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateContactRequest.Email) && e.ErrorCode == "DuplicateEmail");
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateContactRequest.Phone) && e.ErrorCode == "DuplicatePhone");
    }

    [Fact]
    public async Task UpdateValidator_ShouldPassContactIdToExcludeOwnRecordFromDuplicateCheck()
    {
        var contactId = Guid.NewGuid();
        _readRepositoryMock
            .Setup(r => r.ExistsByEmailAsync("maria@example.com", contactId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _readRepositoryMock
            .Setup(r => r.ExistsByPhoneAsync("11987654321", contactId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var validator = new UpdateContactRequestValidator(_readRepositoryMock.Object);
        var request = new UpdateContactRequest("Maria Silva", "maria@example.com", "(11) 98765-4321", true);
        var context = new ValidationContext<UpdateContactRequest>(request);
        context.RootContextData[ValidationRules.ContactIdContextKey] = contactId;

        var result = await validator.ValidateAsync(context);

        result.IsValid.Should().BeTrue();
        _readRepositoryMock.Verify(r => r.ExistsByEmailAsync("maria@example.com", contactId, It.IsAny<CancellationToken>()), Times.Once);
        _readRepositoryMock.Verify(r => r.ExistsByPhoneAsync("11987654321", contactId, It.IsAny<CancellationToken>()), Times.Once);
    }
}
