using NexaStore.Application.AI;

namespace NexaStore.Infrastructure.AI;

public sealed record AgentRoute(
    string AgentId,
    string Intent,
    string ReasonCode);

public interface IAgentRouter
{
    AgentRoute Route(IReadOnlyList<AssistantMessageDto> messages);
}

public sealed class NexaStoreAgentRouter : IAgentRouter
{
    private static readonly string[] CommerceActionTerms =
    [
        "cart", "checkout", "place order", "place the order", "confirm order",
        "buy it for me", "purchase it for me"
    ];
    private static readonly string[] PolicyTerms =
    [
        "policy", "return", "refund", "warranty", "shipping", "cancellation",
        "cancel", "price match", "nexaplus", "nexarewards", "loyalty"
    ];

    private static readonly string[] SupportTerms =
    [
        "troubleshoot", "not working", "issue", "problem", "setup", "set up",
        "install", "driver", "battery drain", "overheating", "dock", "repair"
    ];

    private static readonly string[] EnterpriseTerms =
    [
        "enterprise", "procurement", "deployment", "fleet", "it management",
        "device management", "security baseline", "bulk purchase", "formal quote"
    ];

    private static readonly string[] SalesTerms =
    [
        "recommend", "recommendation", "suggest", "best", "which should i buy",
        "what should i buy", "looking for", "help me choose", "help me find"
    ];

    private static readonly string[] ProductTerms =
    [
        "specification", "specifications", "specs", "compare", "comparison",
        "compatible", "compatibility", "difference between", "cpu", "gpu",
        "ram", "vram", "display", "battery", "weight"
    ];

    public AgentRoute Route(IReadOnlyList<AssistantMessageDto> messages)
    {
        var request = messages.LastOrDefault(message =>
            string.Equals(message.Role, "user", StringComparison.OrdinalIgnoreCase))?.Content
            ?.Trim().ToLowerInvariant() ?? string.Empty;
        var recentConversation = string.Join(
            " ",
            messages.TakeLast(3).Select(message => message.Content.Trim().ToLowerInvariant()));

        if (ContainsAny(request, CommerceActionTerms))
        {
            return new AgentRoute(
                NexaStoreAgentIds.CommerceOperations,
                "cart-and-order-operations",
                "commerce-action-intent-detected");
        }

        if (ContainsAny(request, PolicyTerms))
        {
            return new AgentRoute(
                NexaStoreAgentIds.Policy,
                "policy-and-customer-programs",
                "policy-intent-detected");
        }

        if (ContainsAny(request, SupportTerms))
        {
            return new AgentRoute(
                NexaStoreAgentIds.Support,
                "technical-support",
                "support-intent-detected");
        }

        if (ContainsAny(request, EnterpriseTerms))
        {
            return new AgentRoute(
                NexaStoreAgentIds.Enterprise,
                "enterprise-guidance",
                "enterprise-intent-detected");
        }

        // Shopping intent takes precedence over individual specification words.
        // "Recommend an available laptop with 16 GB VRAM" is a sales-discovery
        // request even though it also contains a product-specification term.
        if (ContainsAny(request, SalesTerms))
        {
            return new AgentRoute(
                NexaStoreAgentIds.Sales,
                "shopping-and-recommendations",
                "sales-intent-detected");
        }

        if (ContainsAny(request, ProductTerms))
        {
            return new AgentRoute(
                NexaStoreAgentIds.Product,
                "product-expertise",
                "product-intent-detected");
        }

        if (ContainsAny(recentConversation, CommerceActionTerms))
        {
            return new AgentRoute(
                NexaStoreAgentIds.CommerceOperations,
                "cart-and-order-operations",
                "commerce-follow-up-context-detected");
        }

        return new AgentRoute(
            NexaStoreAgentIds.Sales,
            "shopping-and-recommendations",
            "sales-default-route");
    }

    private static bool ContainsAny(string value, IEnumerable<string> terms) =>
        terms.Any(term => value.Contains(term, StringComparison.Ordinal));
}
