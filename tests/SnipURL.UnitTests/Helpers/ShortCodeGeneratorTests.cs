using FluentAssertions;
using SnipURL.Application.Common;
using Xunit;

namespace SnipURL.UnitTests.Helpers;

public class ShortCodeGeneratorTests
{
    [Fact]
    public void Generate_ReturnsSevenCharCode_ByDefault()
    {
        var code = ShortCodeGenerator.Generate();
        code.Should().HaveLength(7);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(7)]
    [InlineData(10)]
    public void Generate_ReturnsRequestedLength(int length)
    {
        var code = ShortCodeGenerator.Generate(length);
        code.Should().HaveLength(length);
    }

    [Fact]
    public void Generate_OnlyUsesBase62Alphabet()
    {
        const string alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
        for (int i = 0; i < 100; i++)
        {
            var code = ShortCodeGenerator.Generate();
            code.Should().MatchRegex("^[0-9A-Za-z]+$");
            code.All(c => alphabet.Contains(c)).Should().BeTrue();
        }
    }

    [Fact]
    public void Generate_ProducesUniqueCodesInBulk()
    {
        var codes = Enumerable.Range(0, 1000)
            .Select(_ => ShortCodeGenerator.Generate())
            .ToHashSet();

        // Expect very high uniqueness — collision probability is negligibly small
        codes.Count.Should().BeGreaterThan(990);
    }
}
