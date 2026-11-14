using NexaStore.Infrastructure.AI;

namespace NexaStore.IntegrationTests.Api;

public sealed class MultiAgentOptionsTests
{
    [Fact]
    public void Validate_WithBoundedHandoffPolicy_Succeeds() =>
        new MultiAgentOptions().Validate();

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void Validate_WithUnsafeHandoffLimit_Throws(int maximumHandoffs)
    {
        var options = new MultiAgentOptions { MaximumHandoffs = maximumHandoffs };

        var exception = Assert.Throws<InvalidOperationException>(options.Validate);

        Assert.Contains("between 1 and 3", exception.Message, StringComparison.Ordinal);
    }
}
