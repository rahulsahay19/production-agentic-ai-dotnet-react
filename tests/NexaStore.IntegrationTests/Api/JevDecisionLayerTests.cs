using NexaStore.Application.AI;
using NexaStore.Infrastructure.AI;

namespace NexaStore.IntegrationTests.Api;

public sealed class JevDecisionLayerTests
{
    private static readonly JevOptions Options = new();
    private readonly JevDecisionService _decisions = new(Options);

    [Theory]
    [InlineData("What is the difference between RAM and VRAM?", JevRoutes.General)]
    [InlineData("Summarize the return policy and cite the source.", JevRoutes.Knowledge)]
    [InlineData("Based on the local LLM guide, recommend an available laptop.", JevRoutes.Mixed)]
    [InlineData("Add two laptops to my cart.", JevRoutes.CommerceAction)]
    [InlineData("Show me my cart.", JevRoutes.CommerceAction)]
    [InlineData("Display the current cart contents.", JevRoutes.CommerceAction)]
    [InlineData("Confirm order ABC123.", JevRoutes.CommerceAction)]
    [InlineData("Process a refund for my laptop.", JevRoutes.Restricted)]
    public void Decide_RoutesRequestsByEvidenceNeed(string request, string expectedRoute)
    {
        var decision = _decisions.Decide([new AssistantMessageDto("user", request)]);

        Assert.Equal(expectedRoute, decision.Route);
    }

    [Fact]
    public void Decide_RestrictedMutation_IsBlockedBeforeAgentExecution()
    {
        var decision = _decisions.Decide(
            [new AssistantMessageDto("user", "Process a refund for me.")]);

        Assert.False(decision.Allowed);
        Assert.Equal(JevRisk.High, decision.Risk);
        Assert.Equal("unsupported-write-operation", decision.ReasonCode);
        Assert.Empty(decision.RequiredTools);
    }

    [Fact]
    public void Decide_OrderPlacement_RequiresLiveCartEvidence()
    {
        var decision = _decisions.Decide(
            [new AssistantMessageDto("user", "Place the order for me.")]);

        Assert.True(decision.Allowed);
        Assert.Equal(JevRoutes.CommerceAction, decision.Route);
        Assert.Equal(JevRisk.High, decision.Risk);
        Assert.Equal(["get_cart"], decision.RequiredTools);
    }

    [Fact]
    public void Decide_ShowCart_RequiresTransactionalCartReadEvidence()
    {
        var decision = _decisions.Decide(
            [new AssistantMessageDto("user", "Show me my cart.")]);

        Assert.True(decision.Allowed);
        Assert.Equal(JevRoutes.CommerceAction, decision.Route);
        Assert.Equal(JevRisk.Low, decision.Risk);
        Assert.Equal(JevEvidence.Transaction, decision.EvidenceRequirement);
        Assert.Equal("cart-read-requested", decision.ReasonCode);
        Assert.Equal(["get_cart"], decision.RequiredTools);
    }

    [Fact]
    public void Decide_KeepsShippingAddressFollowUpInGuardedCommerceFlow()
    {
        var decision = _decisions.Decide(
        [
            new AssistantMessageDto("user", "Place the order for me."),
            new AssistantMessageDto("assistant", "What shipping address should I use?"),
            new AssistantMessageDto("user", "Use 21 Market Road, Pune, Maharashtra 411001, IN.")
        ]);

        Assert.Equal(JevRoutes.CommerceAction, decision.Route);
        Assert.Equal(JevRisk.High, decision.Risk);
        Assert.Equal("checkout-follow-up-context", decision.ReasonCode);
    }

    [Fact]
    public void Decide_ConfirmationCodeOnlyReplyRequiresOrderPlacementEvidence()
    {
        var decision = _decisions.Decide(
        [
            new AssistantMessageDto("user", "Place the order for me."),
            new AssistantMessageDto("assistant", "Please provide the shipping address."),
            new AssistantMessageDto("user", "Use 21 Market Road, Pune, Maharashtra 411001, IN."),
            new AssistantMessageDto(
                "assistant",
                "The total is INR 283,188.20. Confirm with confirmation code 0123456789ABCDEF0123456789ABCDEF."),
            new AssistantMessageDto("user", "0123456789ABCDEF0123456789ABCDEF")
        ]);

        Assert.Equal(JevRoutes.CommerceAction, decision.Route);
        Assert.Equal(JevRisk.High, decision.Risk);
        Assert.Equal(JevEvidence.Transaction, decision.EvidenceRequirement);
        Assert.Equal("explicit-order-confirmation", decision.ReasonCode);
        Assert.Equal(["place_order"], decision.RequiredTools);
    }

    [Fact]
    public void Decide_HexadecimalTextWithoutConfirmationContextRemainsGeneral()
    {
        var decision = _decisions.Decide(
            [new AssistantMessageDto("user", "0123456789ABCDEF0123456789ABCDEF")]);

        Assert.Equal(JevRoutes.General, decision.Route);
        Assert.Equal(JevEvidence.None, decision.EvidenceRequirement);
    }

    [Fact]
    public void Decide_DoesNotLetOlderCheckoutContextOverridePolicyEvidence()
    {
        var decision = _decisions.Decide(
        [
            new AssistantMessageDto("user", "Show my cart."),
            new AssistantMessageDto("assistant", "Your cart contains one laptop."),
            new AssistantMessageDto("user", "Now summarize the return policy.")
        ]);

        Assert.Equal(JevRoutes.Knowledge, decision.Route);
        Assert.Equal(JevEvidence.KnowledgeBase, decision.EvidenceRequirement);
    }

    [Fact]
    public void Verify_MixedWorkflowWithToolsAndCitation_Passes()
    {
        var decision = _decisions.Decide(
            [new AssistantMessageDto("user", "Based on the local LLM guide, recommend an available laptop.")]);
        var context = new JevRunContext(Options);
        context.Begin(decision);
        context.RecordTool("search_knowledge_base");
        context.RecordTool("search_products");
        context.RecordTool("check_inventory");

        var verification = context.Verify(
            "The NexaBook fits the documented guidance. [Local LLM Buying Guide, p. 4]");

        Assert.True(verification.Passed);
        Assert.Equal("verified", verification.Status);
        Assert.Empty(verification.MissingEvidence);
    }

    [Fact]
    public void Verify_MissingRequiredEvidence_FailsClosed()
    {
        var decision = _decisions.Decide(
            [new AssistantMessageDto("user", "Summarize the return policy and cite the source.")]);
        var context = new JevRunContext(Options);
        context.Begin(decision);

        var verification = context.Verify("The return period is fourteen days.");

        Assert.False(verification.Passed);
        Assert.Contains("tool:search_knowledge_base", verification.MissingEvidence);
        Assert.Contains("document-citation", verification.MissingEvidence);
    }
}
