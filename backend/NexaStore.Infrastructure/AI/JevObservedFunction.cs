using Microsoft.Extensions.AI;
using System.Reflection;
using System.Text.Json;

namespace NexaStore.Infrastructure.AI
{
    internal sealed class JevObservedFunction(
        AIFunction inner,
        JevRunContext context,
        AiToolActivityTracker? activityTracker = null) : AIFunction
    {
        public override string Name => inner.Name;
        public override string Description => inner.Description;
        public override IReadOnlyDictionary<string, object?> AdditionalProperties => inner.AdditionalProperties;
        public override JsonElement JsonSchema => inner.JsonSchema;
        public override JsonElement? ReturnJsonSchema => inner.ReturnJsonSchema;
        public override JsonSerializerOptions JsonSerializerOptions => inner.JsonSerializerOptions;
        public override MethodInfo? UnderlyingMethod => inner.UnderlyingMethod;
        protected override async ValueTask<object?> InvokeCoreAsync(AIFunctionArguments arguments, CancellationToken cancellationToken)
        {
            var result = await inner.InvokeAsync(arguments, cancellationToken).ConfigureAwait(false);
            context.RecordTool(inner.Name);
            if(activityTracker is not null)
            {
                activityTracker.Record(inner.Name, ToolActivityLabels.Get(inner.Name));
            }
            return result;
        }
    }

    internal static class ToolActivityLabels
    {
        private static readonly IReadOnlyDictionary<string, string> Labels =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["search_products"] = "Searched the live product catalog",
                ["get_product_details"] = "Read live product specifications",
                ["list_product_categories"] = "Read live product categories",
                ["check_inventory"] = "Checked live inventory availability",
                ["search_knowledge_base"] = "Searched the indexed NexaStore documents",
                ["get_cart"] = "Read the current customer cart",
                ["add_to_cart"] = "Added the requested product to the customer cart",
                ["update_cart_item"] = "Updated the customer cart quantity",
                ["remove_cart_item"] = "Removed the requested product from the customer cart",
                ["prepare_order"] = "Prepared checkout totals and confirmation",
                ["place_order"] = "Submitted the explicitly confirmed order for human approval"
            };

        public static string Get(string toolName) =>
            Labels.TryGetValue(toolName, out var label) ? label : $"Used {toolName}";
    }
}
