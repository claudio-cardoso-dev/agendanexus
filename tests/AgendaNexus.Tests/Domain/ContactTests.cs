using AgendaNexus.Domain.Entities;
using AgendaNexus.Domain.Exceptions;
using FluentAssertions;

namespace AgendaNexus.Tests.Domain;

public sealed class ContactTests
{
    private static readonly Guid OwnerUserId = Guid.NewGuid();

    [Fact]
    public void Constructor_ShouldCreateNormalizedActiveContact()
    {
        var contact = new Contact(OwnerUserId, "  Maria Silva  ", "  MARIA.Silva@Example.COM ", "+55 (11) 98765-4321", hasWhatsApp: true);

        contact.Id.Should().NotBeEmpty();
        contact.UserId.Should().Be(OwnerUserId);
        contact.Name.Should().Be("Maria Silva");
        contact.Email.Should().Be("maria.silva@example.com");
        contact.Phone.Should().Be("11987654321");
        contact.IsActive.Should().BeTrue();
        contact.HasWhatsApp.Should().BeTrue();
        contact.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
        contact.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public void Constructor_ShouldThrowDomainException_WhenUserIdIsEmpty()
    {
        var act = () => new Contact(Guid.Empty, "Maria Silva", "maria@example.com", "11987654321");

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Constructor_ShouldThrowDomainException_WhenNameIsTooShort()
    {
        var act = () => new Contact(OwnerUserId, "Ab", "ab@example.com", "11987654321");

        act.Should().Throw<DomainException>()
            .WithMessage("*3 caracteres*");
    }

    [Fact]
    public void Update_ShouldNormalizeFieldsAndSetUpdatedAt()
    {
        var contact = new Contact(OwnerUserId, "Maria Silva", "maria@example.com", "11987654321");

        contact.Update("  João Pedro  ", "JOAO@EXAMPLE.COM", "(21) 3456-7890", isActive: false, hasWhatsApp: true);

        contact.Name.Should().Be("João Pedro");
        contact.Email.Should().Be("joao@example.com");
        contact.Phone.Should().Be("2134567890");
        contact.IsActive.Should().BeFalse();
        contact.HasWhatsApp.Should().BeTrue();
        contact.UpdatedAt.Should().NotBeNull();
    }

    [Fact]
    public void DeactivateAndActivate_ShouldToggleIsActiveAndUpdateTimestamp()
    {
        var contact = new Contact(OwnerUserId, "Ana Costa", "ana@example.com", "31987654321");

        contact.Deactivate();
        contact.IsActive.Should().BeFalse();
        contact.UpdatedAt.Should().NotBeNull();

        var firstUpdate = contact.UpdatedAt;

        contact.Activate();
        contact.IsActive.Should().BeTrue();
        contact.UpdatedAt.Should().NotBeNull();
        contact.UpdatedAt.Should().BeOnOrAfter(firstUpdate!.Value);
    }
}
