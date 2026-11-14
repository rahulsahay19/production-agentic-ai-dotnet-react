using System.Text.RegularExpressions;
using NexaStore.Application.AI;

namespace NexaStore.Infrastructure.AI;

public interface IJevDecisionService
{
    JevDecisionDto Decide(IReadOnlyList<AssistantMessageDto> messages);
}

public sealed class JevDecisionService(JevOptions options) : IJevDecisionService
{
    private static readonly string[] RestrictedPhrases =
    [
        "cancel my order", "cancel the order",
        "issue a refund", "process a refund", "change my account", "delete my account"
    ];

    private static readonly string[] CartReadTerms = ["show my cart", "view my cart", "what is in my cart", "what's in my cart"];
    private static readonly string[] CartAddTerms = ["add to cart", "add it to my cart", "put in my cart", "put it in my cart"];
    private static readonly string[] CartUpdateTerms = ["update cart", "change cart quantity", "change the quantity"];
    private static readonly string[] CartRemoveTerms = ["remove from cart", "remove it from my cart", "delete from cart"];
    private static readonly string[] OrderConfirmationTerms = ["confirm order", "confirm the order", "place confirmed order"];
    private static readonly string[] CheckoutTerms =
    [
        "checkout", "place order", "place the order", "place an order", "buy it for me",
        "purchase it for me", "prepare order", "order preview"
    ];

    private static readonly string[] KnowledgeTerms =
    [
        "policy", "return window", "warranty", "buying guide", "guide",
        "manual", "support document", "customer program", "nexaplus", "nexarewards",
        "cite", "source", "document"
    ];

    private static readonly string[] CommerceTerms =
    [
        "product", "laptop", "gpu", "workstation", "monitor", "price", "cost",
        "stock", "inventory", "available", "specification", "vram", "ram"
    ];

    private static readonly string[] InventoryTerms =
    [
        "stock", "inventory", "available", "availability", "units", "quantity"
    ];

    public JevDecisionDto Decide(IReadOnlyList<AssistantMessageDto> messages)
    {
        var request = messages.LastOrDefault(message =>
            string.Equals(message.Role, "user", StringComparison.OrdinalIgnoreCase))?.Content ?? string.Empty;
        var normalized = request.Trim().ToLowerInvariant();
        var recentUserConversation = string.Join(
            " ",
            messages.Where(message => string.Equals(message.Role, "user", StringComparison.OrdinalIgnoreCase))
                .TakeLast(2)
                .Select(message => message.Content.Trim().ToLowerInvariant()));
        var hasRecentConfirmationPrompt = messages
            .TakeLast(4)
            .Any(message =>
                string.Equals(message.Role, "assistant", StringComparison.OrdinalIgnoreCase)
                && message.Content.Contains("confirmation code", StringComparison.OrdinalIgnoreCase));

        if (!options.Enabled)
        {
            return new JevDecisionDto(
                JevRoutes.General, JevRisk.Low, JevEvidence.None, true,
                "jev-disabled", []);
        }

        if (options.BlockUnsupportedMutations && IsRestrictedOperation(normalized))
        {
            return new JevDecisionDto(
                JevRoutes.Restricted, JevRisk.High, JevEvidence.None, false,
                "unsupported-write-operation", []);
        }

        if (ContainsAny(normalized, OrderConfirmationTerms)
            || (hasRecentConfirmationPrompt && ContainsOrderConfirmationCode(normalized)))
        {
            return new JevDecisionDto(
                JevRoutes.CommerceAction, JevRisk.High, JevEvidence.Transaction, true,
                "explicit-order-confirmation", ["place_order"]);
        }

        if (ContainsAny(normalized, CheckoutTerms))
        {
            return new JevDecisionDto(
                JevRoutes.CommerceAction, JevRisk.High, JevEvidence.Transaction, true,
                "checkout-context-required", ["get_cart"]);
        }

        if (ContainsAny(normalized, CartAddTerms)
            || (normalized.StartsWith("add ", StringComparison.Ordinal)
                && normalized.Contains("cart", StringComparison.Ordinal)))
        {
            return new JevDecisionDto(
                JevRoutes.CommerceAction, JevRisk.Medium, JevEvidence.Transaction, true,
                "cart-addition-requested", ["search_products", "add_to_cart"]);
        }

        if (ContainsAny(normalized, CartUpdateTerms))
        {
            return new JevDecisionDto(
                JevRoutes.CommerceAction, JevRisk.Medium, JevEvidence.Transaction, true,
                "cart-update-requested", ["get_cart", "update_cart_item"]);
        }

        if (ContainsAny(normalized, CartRemoveTerms))
        {
            return new JevDecisionDto(
                JevRoutes.CommerceAction, JevRisk.Medium, JevEvidence.Transaction, true,
                "cart-removal-requested", ["get_cart", "remove_cart_item"]);
        }

        if (IsCartReadRequest(normalized))
        {
            return new JevDecisionDto(
                JevRoutes.CommerceAction, JevRisk.Low, JevEvidence.Transaction, true,
                "cart-read-requested", ["get_cart"]);
        }

        var needsKnowledge = ContainsAny(normalized, KnowledgeTerms);
        var needsCommerce = ContainsAny(normalized, CommerceTerms);
        var needsInventory = ContainsAny(normalized, InventoryTerms);

        if (!needsKnowledge
            && !needsCommerce
            && ContainsAny(recentUserConversation, CheckoutTerms))
        {
            return new JevDecisionDto(
                JevRoutes.CommerceAction, JevRisk.High, JevEvidence.Transaction, true,
                "checkout-follow-up-context", ["get_cart"]);
        }

        if (!needsKnowledge && IsGeneralConceptQuestion(normalized))
        {
            return new JevDecisionDto(
                JevRoutes.General, JevRisk.Low, JevEvidence.None, true,
                "general-technical-guidance", []);
        }

        if (needsKnowledge && needsCommerce)
        {
            var tools = new List<string> { "search_knowledge_base", "search_products" };
            if (needsInventory) tools.Add("check_inventory");
            return new JevDecisionDto(
                JevRoutes.Mixed, JevRisk.Medium, JevEvidence.Combined, true,
                "document-and-live-commerce-claims", tools);
        }

        if (needsKnowledge)
        {
            return new JevDecisionDto(
                JevRoutes.Knowledge, JevRisk.Medium, JevEvidence.KnowledgeBase, true,
                "document-grounded-claim", ["search_knowledge_base"]);
        }

        if (needsCommerce)
        {
            var tools = new List<string> { "search_products" };
            if (needsInventory) tools.Add("check_inventory");
            return new JevDecisionDto(
                JevRoutes.Commerce, JevRisk.Medium, JevEvidence.LiveCommerce, true,
                "live-commerce-claim", tools);
        }

        return new JevDecisionDto(
            JevRoutes.General, JevRisk.Low, JevEvidence.None, true,
            "general-technical-guidance", []);
    }

    private static bool ContainsAny(string value, IEnumerable<string> terms) =>
        terms.Any(term => value.Contains(term, StringComparison.Ordinal));

    private static bool IsRestrictedOperation(string value) =>
        ContainsAny(value, RestrictedPhrases);

    private static bool IsCartReadRequest(string value) =>
        ContainsAny(value, CartReadTerms)
        || (value.Contains("cart", StringComparison.Ordinal)
            && (value.StartsWith("show", StringComparison.Ordinal)
                || value.StartsWith("view", StringComparison.Ordinal)
                || value.StartsWith("display", StringComparison.Ordinal)
                || value.StartsWith("list", StringComparison.Ordinal)
                || value.StartsWith("what", StringComparison.Ordinal)));

    private static bool ContainsOrderConfirmationCode(string value) =>
        Regex.IsMatch(value, @"\b[0-9a-f]{32}\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static bool IsGeneralConceptQuestion(string value) =>
        (value.StartsWith("what is ", StringComparison.Ordinal)
         || value.StartsWith("what are ", StringComparison.Ordinal)
         || value.Contains("difference between", StringComparison.Ordinal)
         || value.StartsWith("explain ", StringComparison.Ordinal))
        && !value.Contains("nexastore", StringComparison.Ordinal)
        && !value.Contains("current", StringComparison.Ordinal)
        && !value.Contains("available", StringComparison.Ordinal)
        && !value.Contains("product", StringComparison.Ordinal)
        && !value.Contains("laptop", StringComparison.Ordinal)
        && !value.Contains("workstation", StringComparison.Ordinal);
}

public static class JevRoutes
{
    public const string General = "general";
    public const string Commerce = "commerce";
    public const string Knowledge = "knowledge";
    public const string Mixed = "mixed";
    public const string Restricted = "restricted";
    public const string CommerceAction = "commerce-action";
    public static readonly IReadOnlyList<string> All = [General, Commerce, Knowledge, Mixed, CommerceAction, Restricted];
}

public static class JevRisk
{
    public const string Low = "low";
    public const string Medium = "medium";
    public const string High = "high";
}

public static class JevEvidence
{
    public const string None = "none";
    public const string LiveCommerce = "live-commerce";
    public const string KnowledgeBase = "knowledge-base";
    public const string Combined = "knowledge-and-live-commerce";
    public const string Transaction = "transaction";
    public static readonly IReadOnlyList<string> All = [None, LiveCommerce, KnowledgeBase, Combined, Transaction];
}
