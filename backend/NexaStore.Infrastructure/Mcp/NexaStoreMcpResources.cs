using ModelContextProtocol.Server;
using System.Text.Json;

namespace NexaStore.Infrastructure.Mcp
{
    [McpServerResourceType]
    public sealed class NexaStoreMcpResources
    {
        [McpServerResource(
            UriTemplate = "nexastore://capabilities",
            Name = "nexastore-capabilities",
            Title = "NexaStore MCP capabilities",
            MimeType = "application/json")]
        public string GetCapabilities() => JsonSerializer.Serialize(new
        {
            service = "NexaStore",
            version = "1.0",
            transport = "Streamable HTTP",
            access = "read-only plus guarded demo-customer commerce operations",
            domains = new[] { "catalogue", "product-details", "inventory", "categories", "knowledge-base", "cart", "checkout" },
            grounding = new
            {
                retrieval = "hybrid",
                citations = true,
                insufficientEvidenceRefusal = true
            },
            boundaries = new[]
            {
            "configured demo customer only",
            "explicit order preview and confirmation required",
            "no order cancellation",
            "no refunds",
            "no account changes",
            "local course environment; authenticate before public deployment"
        }
        });
    }
}
