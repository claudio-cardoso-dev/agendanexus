using AgendaNexus.Infrastructure.Repositories;
using FluentAssertions;

namespace AgendaNexus.Tests.Infrastructure;

public sealed class ContactReadRepositoryTests
{
    [Theory]
    [InlineData("maria 2")]
    [InlineData("Maria 3")]
    [InlineData("teste2@teste.com")]
    [InlineData("Joao Silva")]
    [InlineData("   ")]
    [InlineData("---")]
    public void ExtractPhoneSearchDigits_ShouldReturnNull_WhenSearchContainsLettersOrNoDigits(string search)
    {
        var result = ContactReadRepository.ExtractPhoneSearchDigits(search);

        result.Should().BeNull();
    }

    [Theory]
    [InlineData("(11) 98765-4321", "11987654321")]
    [InlineData("+55 (11) 98765-4321", "11987654321")]
    [InlineData("(11) 98765", "1198765")]
    [InlineData("98765-4321", "987654321")]
    [InlineData("213456", "213456")]
    public void ExtractPhoneSearchDigits_ShouldReturnNormalizedDigits_WhenSearchIsPhoneLike(
        string search,
        string expectedDigits)
    {
        var result = ContactReadRepository.ExtractPhoneSearchDigits(search);

        result.Should().Be(expectedDigits);
    }
}
