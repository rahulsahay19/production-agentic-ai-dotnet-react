using NexaStore.Application.AI;
using NexaStore.Infrastructure.AI;

namespace NexaStore.IntegrationTests.Api;

public sealed class MultiAgentRoutingTests
{
    private readonly NexaStoreAgentRouter _router = new();

    [Theory]
    [InlineData("Recommend an available laptop for local LLMs.", NexaStoreAgentIds.Sales)]
    [InlineData("Recommend an available AI-ready laptop with at least 16 GB VRAM for running local LLMs.", NexaStoreAgentIds.Sales)]
    [InlineData("Compare the RAM and VRAM specifications.", NexaStoreAgentIds.Product)]
    [InlineData("Compare the RAM, VRAM, and availability of these laptops.", NexaStoreAgentIds.Product)]
    [InlineData("My docking station is not working.", NexaStoreAgentIds.Support)]
    [InlineData("Summarize the return policy.", NexaStoreAgentIds.Policy)]
    [InlineData("We need an enterprise fleet deployment plan.", NexaStoreAgentIds.Enterprise)]
    [InlineData("Add this laptop to my cart.", NexaStoreAgentIds.CommerceOperations)]
    [InlineData("Confirm the order using code 0123456789ABCDEF0123456789ABCDEF.", NexaStoreAgentIds.CommerceOperations)]
    public void Route_SelectsNarrowestSpecialist(string request, string expectedAgent)
    {
        var route = _router.Route([new AssistantMessageDto("user", request)]);

        Assert.Equal(expectedAgent, route.AgentId);
        Assert.False(string.IsNullOrWhiteSpace(route.ReasonCode));
    }

    [Fact]
    public void Route_BareConfirmationCodeUsesRecentConfirmationContext()
    {
        var route = _router.Route(
        [
            new AssistantMessageDto("assistant",
                "The order total is INR 283,188.20. Confirm with confirmation code 0123456789ABCDEF0123456789ABCDEF."),
            new AssistantMessageDto("user", "0123456789ABCDEF0123456789ABCDEF")
        ]);

        Assert.Equal(NexaStoreAgentIds.CommerceOperations, route.AgentId);
        Assert.Equal("order-confirmation-code-detected", route.ReasonCode);
    }

    [Fact]
    public void Route_BareHexWithoutConfirmationContextDoesNotAuthorizeCommerceAction()
    {
        var route = _router.Route(
            [new AssistantMessageDto("user", "0123456789ABCDEF0123456789ABCDEF")]);

        Assert.NotEqual(NexaStoreAgentIds.CommerceOperations, route.AgentId);
    }

    [Fact]
    public void Route_KeepsImmediateCheckoutFollowUpWithCommerceOperations()
    {
        var route = _router.Route(
        [
            new AssistantMessageDto("user", "Place the order."),
            new AssistantMessageDto("assistant", "What shipping address should I use?"),
            new AssistantMessageDto("user", "Use 21 Market Road, Pune, Maharashtra 411001, IN.")
        ]);

        Assert.Equal(NexaStoreAgentIds.CommerceOperations, route.AgentId);
        Assert.Equal("commerce-follow-up-context-detected", route.ReasonCode);
    }

    [Fact]
    public void Route_DoesNotLetOlderCommerceContextOverrideANewExplicitIntent()
    {
        var route = _router.Route(
        [
            new AssistantMessageDto("user", "Show my cart."),
            new AssistantMessageDto("assistant", "Your cart contains one laptop."),
            new AssistantMessageDto("user", "Now summarize the return policy.")
        ]);

        Assert.Equal(NexaStoreAgentIds.Policy, route.AgentId);
    }

    [Fact]
    public void Catalog_UsesLeastPrivilegeToolSets()
    {
        var catalog = new NexaStoreAgentCatalog();

        var policy = catalog.GetRequired(NexaStoreAgentIds.Policy);
        var sales = catalog.GetRequired(NexaStoreAgentIds.Sales);

        Assert.Equal(["search_knowledge_base"], policy.AllowedTools);
        Assert.Contains("search_products", sales.AllowedTools);
        Assert.Contains("check_inventory", sales.AllowedTools);
        var product = catalog.GetRequired(NexaStoreAgentIds.Product);
        Assert.Contains("check_inventory", product.AllowedTools);
        var commerce = catalog.GetRequired(NexaStoreAgentIds.CommerceOperations);
        Assert.Contains("add_to_cart", commerce.AllowedTools);
        Assert.Contains("place_order", commerce.AllowedTools);
        Assert.DoesNotContain("add_to_cart", policy.AllowedTools);
        Assert.Equal(6, catalog.All.Count);
    }

    [Theory]
    [InlineData("Recommend an available AI-ready laptop with at least 16 GB VRAM for running local LLMs.")]
    [InlineData("Compare the VRAM and availability of these laptops.")]
    public void Route_SelectedSpecialistCanSupplyAllJevEvidence(string request)
    {
        var messages = new[] { new AssistantMessageDto("user", request) };
        var route = _router.Route(messages);
        var decision = new JevDecisionService(new JevOptions()).Decide(messages);
        var specialist = new NexaStoreAgentCatalog().GetRequired(route.AgentId);

        Assert.Empty(decision.RequiredTools.Except(specialist.AllowedTools, StringComparer.Ordinal));
    }
}
