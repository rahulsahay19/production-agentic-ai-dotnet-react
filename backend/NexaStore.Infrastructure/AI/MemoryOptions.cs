namespace NexaStore.Infrastructure.AI
{
    public sealed class MemoryOptions
    {
        public const string SectionName = "Memory";
        public bool Enabled { get; init; } = true;
        public int RecentMessageLimit { get; init; } = 12;
        public int MaximumStoredMessages { get; init; } = 100;
        public int SummaryTriggerMessageCount { get; init; } = 20;
        public int ConversationLifetimeDays { get; init; } = 30;

     public void Validate()
        {
            if (RecentMessageLimit is < 2 or > 40) throw new InvalidOperationException("Memory:RecentMessageLimit must be between 2 and 40.");
            if (MaximumStoredMessages < RecentMessageLimit || MaximumStoredMessages > 500) throw new InvalidOperationException("Memory:MaximumStoredMessages must be between RecentMessageLimit and 500.");
            if (SummaryTriggerMessageCount < RecentMessageLimit || SummaryTriggerMessageCount > MaximumStoredMessages) throw new InvalidOperationException("Memory:SummaryTriggerMessageCount must be between RecentMessageLimit and MaximumStoredMessages.");
            if (ConversationLifetimeDays is < 1 or > 365) throw new InvalidOperationException("Memory:ConversationLifetimeDays must be between 1 and 365.");
        }
    }
}
