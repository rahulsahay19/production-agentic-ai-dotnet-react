namespace NexaStore.Infrastructure.AI
{
    public sealed class CommerceAgentOptions
    {
        public const string SectionName = "CommerceAgent";

        //TODO: Change this with actual customer id post auth
        public Guid CustomerId { get; init; } =
            Guid.Parse("11111111-1111-1111-1111-111111111111");

        public int ConfirmationLifetimeMinutes { get; init; } = 15;

        public void Validate()
        {
            if(CustomerId == Guid.Empty)
            {
                throw new InvalidOperationException("CommerceAgent:CustomerId is required");
            }
            if(ConfirmationLifetimeMinutes is < 1 or > 60)
            {
                throw new InvalidOperationException(
                    "CommerceAgent:ConfirmationLifetimeMinutes must be between 1 and 60");
            }
        }
    }
}
