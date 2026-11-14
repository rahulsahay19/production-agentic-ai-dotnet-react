namespace NexaStore.Infrastructure.AI
{
    public sealed class MultiAgentOptions
    {
        public const string SectionName = "MultiAgent";
        public bool Enabled { get; init; } = true;
        public string OrchestratorName { get; init; } = "NexaStore Orchestrator";
        public int MaximumHandoffs { get; init; } = 1;

        public void Validate()
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(OrchestratorName);
            if(MaximumHandoffs is < 1 or > 3)
            {
                throw new InvalidOperationException("MultiAgent:MaximumHandoffs must be between 1 and 3");
            }
        }
    }
}
