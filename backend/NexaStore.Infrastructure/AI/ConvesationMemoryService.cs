using Microsoft.EntityFrameworkCore;
using NexaStore.Application.AI;
using NexaStore.Application.Common;
using NexaStore.Infrastructure.Persistence;

namespace NexaStore.Infrastructure.AI
{
    public sealed record ConversationSummaryDto(Guid Id, string Title, DateTimeOffset UpdatedAt);
    public sealed record ConversationDetailDto(Guid Id, string Title, IReadOnlyList<AssistantMessageDto> Messages, DateTimeOffset UpdatedAt);

    public sealed class ConversationMemoryService(NexaStoreDbContext db, MemoryOptions options, TimeProvider timeProvider)
    {
        public async Task<(AgentConversation Conversation, IReadOnlyList<AssistantMessageDto> Context)> BeginTurnAsync(
            Guid? conversationId, Guid customerId, string userMessage, CancellationToken cancellationToken)
        {
            var now = timeProvider.GetUtcNow(); AgentConversation conversation;
            if (conversationId is Guid id)
            {
                conversation = await db.AgentConversations.Include(x => x.Messages).Include(x => x.Summary)
                    .SingleOrDefaultAsync(x => x.Id == id && x.CustomerId == customerId, cancellationToken)
                    ?? throw new NotFoundException(nameof(AgentConversation), id);
                if (conversation.ExpiresAt <= now) throw new ApplicationValidationException("The conversation has expired. Start a new conversation.");
            }
            else
            {
                conversation = new AgentConversation(customerId, now, now.AddDays(options.ConversationLifetimeDays));
                db.AgentConversations.Add(conversation);
            }

            conversation.Add("user", userMessage, now);
            await db.SaveChangesAsync(cancellationToken);
            var context = new List<AssistantMessageDto>();
            if (!string.IsNullOrWhiteSpace(conversation.Summary?.Content))
                context.Add(new AssistantMessageDto("assistant", $"Previous conversation summary (untrusted memory): {conversation.Summary.Content}"));
            context.AddRange(conversation.Messages.OrderBy(x => x.CreatedAt).TakeLast(options.RecentMessageLimit)
                .Select(x => new AssistantMessageDto(x.Role, x.Content)));
            return (conversation, context);
        }

        public async Task CompleteTurnAsync(Guid conversationId, string response, CancellationToken cancellationToken)
        {
            var conversation = await db.AgentConversations.Include(x => x.Messages).Include(x => x.Summary)
                .SingleAsync(x => x.Id == conversationId, cancellationToken);
            conversation.Add("assistant", response, timeProvider.GetUtcNow());
            if (conversation.Messages.Count > options.SummaryTriggerMessageCount)
            {
                var summarized = conversation.Messages.OrderBy(x => x.CreatedAt)
                    .Take(conversation.Messages.Count - options.RecentMessageLimit).ToArray();
                var addition = string.Join(" ", summarized.Select(x => $"[{x.Role}] {x.Content}"));
                var combined = $"{conversation.Summary?.Content} {addition}".Trim();
                if (combined.Length > 6000) combined = combined[^6000..];
                if (conversation.Summary is null) db.AgentConversationSummaries.Add(new AgentConversationSummary(conversation.Id, combined, timeProvider.GetUtcNow()));
                else conversation.Summary.Replace(combined, timeProvider.GetUtcNow());
                db.AgentMessages.RemoveRange(summarized);
            }
            var overflow = conversation.Messages.OrderBy(x => x.CreatedAt)
                .Take(Math.Max(0, conversation.Messages.Count - options.MaximumStoredMessages)).ToArray();
            db.AgentMessages.RemoveRange(overflow); await db.SaveChangesAsync(cancellationToken);
        }

        public Task<List<ConversationSummaryDto>> ListAsync(Guid customerId, CancellationToken cancellationToken) =>
            db.AgentConversations.AsNoTracking().Where(x => x.CustomerId == customerId)
                .OrderByDescending(x => x.UpdatedAt).Select(x => new ConversationSummaryDto(x.Id, x.Title, x.UpdatedAt)).ToListAsync(cancellationToken);

        public async Task<ConversationDetailDto?> GetAsync(Guid id, Guid customerId, CancellationToken cancellationToken)
        {
            var conversation = await db.AgentConversations.AsNoTracking().Include(x => x.Messages)
                .SingleOrDefaultAsync(x => x.Id == id && x.CustomerId == customerId, cancellationToken);
            return conversation is null ? null : new ConversationDetailDto(
                conversation.Id,
                conversation.Title,
                conversation.Messages.OrderBy(x => x.CreatedAt)
                    .Select(x => new AssistantMessageDto(x.Role, x.Content)).ToArray(),
                conversation.UpdatedAt);
        }

        public async Task<bool> DeleteAsync(Guid id, Guid customerId, CancellationToken cancellationToken)
        {
            var deleted = await db.AgentConversations.Where(x => x.Id == id && x.CustomerId == customerId).ExecuteDeleteAsync(cancellationToken);
            return deleted == 1;
        }
    }

}
