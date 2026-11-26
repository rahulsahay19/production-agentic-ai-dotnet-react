namespace NexaStore.Infrastructure.AI
{
    public sealed class AgentConversation
    {
        private AgentConversation(){}
        public AgentConversation(Guid customerId, DateTimeOffset now, DateTimeOffset expiresAt)
        {
            Id = Guid.NewGuid();
            CustomerId = customerId;
            CreatedAt = UpdatedAt = now;
            ExpiresAt = expiresAt;
        }
        public Guid Id { get; private set; }
        public Guid CustomerId { get; private set; }
        public string Title { get; private set; } = "New Conversation";
        public DateTimeOffset CreatedAt { get; private set; }
        public DateTimeOffset UpdatedAt { get; private set; }
        public DateTimeOffset ExpiresAt { get; private set; }
        public List<AgentMemoryMessage> Messages { get; private set; } = [];
        public AgentConversationSummary? Summary { get; private set; }

        public void Add(string role, string content, DateTimeOffset now)
        {
            Messages.Add(new AgentMemoryMessage(Id, role, content, now));
            UpdatedAt = now;
            if(role == "user" && Title == "New Conversation")
            {
                Title = content.Length <= 80 ? content : content[..80];
            }
        }
    }
    public sealed class AgentConversationSummary
    {
        private AgentConversationSummary() { }
        public AgentConversationSummary(Guid conversationId, string content, DateTimeOffset updatedAt)
        { ConversationId = conversationId; Content = content; UpdatedAt = updatedAt; }
        public Guid ConversationId { get; private set; }
        public string Content { get; private set; } = string.Empty;
        public DateTimeOffset UpdatedAt { get; private set; }
        public void Replace(string content, DateTimeOffset updatedAt) { Content = content; UpdatedAt = updatedAt; }
    }

    public sealed class AgentMemoryMessage
    {
        private AgentMemoryMessage() { }
        internal AgentMemoryMessage(Guid conversationId, string role, string content, DateTimeOffset createdAt)
        { Id = Guid.NewGuid(); ConversationId = conversationId; Role = role; Content = content; CreatedAt = createdAt; }
        public Guid Id { get; private set; }
        public Guid ConversationId { get; private set; }
        public string Role { get; private set; } = string.Empty;
        public string Content { get; private set; } = string.Empty;
        public DateTimeOffset CreatedAt { get; private set; }
    }

    public sealed class AgentWorkflowState
    {
        private AgentWorkflowState() { }
        public AgentWorkflowState(Guid customerId, string confirmationHash, string payload, string cartFingerprint, DateTimeOffset createdAt, DateTimeOffset expiresAt)
        { Id = Guid.NewGuid(); CustomerId = customerId; ConfirmationHash = confirmationHash; Payload = payload; CartFingerprint = cartFingerprint; CreatedAt = createdAt; ExpiresAt = expiresAt; }
        public Guid Id { get; private set; }
        public Guid CustomerId { get; private set; }
        public string ConfirmationHash { get; private set; } = string.Empty;
        public string Payload { get; private set; } = string.Empty;
        public string CartFingerprint { get; private set; } = string.Empty;
        public DateTimeOffset CreatedAt { get; private set; }
        public DateTimeOffset ExpiresAt { get; private set; }
        public Guid? OrderId { get; private set; }
        public void Complete(Guid orderId) => OrderId = orderId;
    }

}
