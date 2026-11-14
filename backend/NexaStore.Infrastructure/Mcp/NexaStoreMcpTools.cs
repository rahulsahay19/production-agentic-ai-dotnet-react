using ModelContextProtocol.Server;
using NexaStore.Infrastructure.AI;
using System.ComponentModel;

namespace NexaStore.Infrastructure.Mcp
{
    [McpServerToolType]
    public sealed class NexaStoreMcpTools(NexaStoreAiTools tools)
    {
        [McpServerTool(Name = "search_products", Title = "Search NexaStore products", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
        [Description("Search the live NexaStore product catalogue using bounded purchasing requirements.")]
        public Task<ProductSearchToolResult> SearchProductsAsync(
            [Description("Optional distinctive product name, SKU, brand, or specific use-case term. Do not pass the complete user request, category phrases, or RAM, VRAM, price, and capability requirements here; use their structured parameters instead.")] string? keyword = null,
            [Description("Category name or slug.")] string? category = null,
            [Description("Brand name.")] string? brand = null,
            [Description("Maximum price in the listed currency.")] decimal? maximumPrice = null,
            [Description("Minimum system RAM in GB.")] int? minimumRamGb = null,
            [Description("Minimum GPU VRAM in GB.")] int? minimumVramGb = null,
            [Description("Require AI-ready products.")] bool? aiReady = null,
            [Description("Require local-LLM-ready products.")] bool? localLlmReady = null,
            CancellationToken cancellationToken = default) =>
            tools.SearchProductsAsync(keyword, category, brand, maximumPrice, minimumRamGb, minimumVramGb, aiReady, localLlmReady, cancellationToken);

        [McpServerTool(Name = "get_product_details", Title = "Get product details", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
        [Description("Get current specifications, capabilities, price, and stock for one product ID.")]
        public Task<ProductDetailsLookupToolResult> GetProductDetailsAsync(Guid productId, CancellationToken cancellationToken = default) =>
            tools.GetProductDetailsAsync(productId, cancellationToken);

        [McpServerTool(Name = "list_product_categories", Title = "List product categories", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
        [Description("List the current NexaStore product categories and slugs.")]
        public Task<IReadOnlyCollection<CategoryToolResult>> ListCategoriesAsync(CancellationToken cancellationToken = default) =>
            tools.ListCategoriesAsync(cancellationToken);

        [McpServerTool(Name = "check_inventory", Title = "Check inventory", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
        [Description("Check live inventory availability for a product and a requested quantity from 1 through 20.")]
        public Task<InventoryToolResult> CheckInventoryAsync(Guid productId, int quantity, CancellationToken cancellationToken = default) =>
            tools.CheckInventoryAsync(productId, quantity, cancellationToken);

        [McpServerTool(Name = "search_knowledge_base", Title = "Search NexaStore knowledge", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
        [Description("Search indexed NexaStore policies, support guides, buying guides, product manuals, programmes, and catalogues with grounded citations.")]
        public Task<KnowledgeSearchToolResult> SearchKnowledgeAsync(
            [Description("Focused question or search query.")] string query,
            [Description("Number of passages to return, from 1 through 8.")] int limit = 5,
            CancellationToken cancellationToken = default) =>
            tools.SearchKnowledgeAsync(query, limit, cancellationToken);

        [McpServerTool(Name = "get_cart", Title = "Get customer cart", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
        [Description("Read the configured demo customer's current cart.")]
        public Task<CartToolResult> GetCartAsync(CancellationToken cancellationToken = default) =>
            tools.GetCartAsync(cancellationToken);

        [McpServerTool(Name = "add_to_cart", Title = "Add product to cart", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false, UseStructuredContent = true)]
        [Description("Add an explicitly requested product and quantity to the configured demo customer's cart.")]
        public Task<CartToolResult> AddToCartAsync(Guid productId, int quantity, CancellationToken cancellationToken = default) =>
            tools.AddToCartAsync(productId, quantity, cancellationToken);

        [McpServerTool(Name = "update_cart_item", Title = "Update cart quantity", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
        [Description("Update an existing cart product to the explicitly requested quantity.")]
        public Task<CartToolResult> UpdateCartItemAsync(Guid productId, int quantity, CancellationToken cancellationToken = default) =>
            tools.UpdateCartItemAsync(productId, quantity, cancellationToken);

        [McpServerTool(Name = "remove_cart_item", Title = "Remove product from cart", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false, UseStructuredContent = true)]
        [Description("Remove an explicitly requested product from the configured demo customer's cart.")]
        public Task<CartToolResult> RemoveCartItemAsync(Guid productId, CancellationToken cancellationToken = default) =>
            tools.RemoveCartItemAsync(productId, cancellationToken);

        [McpServerTool(Name = "prepare_order", Title = "Prepare order preview", ReadOnly = true, Destructive = false, Idempotent = false, OpenWorld = false, UseStructuredContent = true)]
        [Description("Prepare checkout totals and a short-lived confirmation code without placing the order.")]
        public Task<OrderPreviewToolResult> PrepareOrderAsync(
            string recipientName,
            string line1,
            string city,
            string stateOrProvince,
            string postalCode,
            string countryCode,
            CancellationToken cancellationToken = default) =>
            tools.PrepareOrderAsync(recipientName, line1, city, stateOrProvince, postalCode, countryCode, cancellationToken);

        [McpServerTool(Name = "place_order", Title = "Place confirmed order", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
        [Description("Place a prepared order only with the exact unexpired confirmation code explicitly confirmed by the user.")]
        public Task<OrderPlacementToolResult> PlaceOrderAsync(string confirmationCode, CancellationToken cancellationToken = default) =>
            tools.PlaceOrderAsync(confirmationCode, cancellationToken);
    }

}
