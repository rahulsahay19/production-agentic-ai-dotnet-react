using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace NexaStore.Infrastructure.AI
{
    internal sealed class AgentMemoryConfiguration : IEntityTypeConfiguration<AgentConversation>
    {
       public void Configure(EntityTypeBuilder<AgentConversation> builder)
       {
            builder.ToTable("agent_conversation");
            builder.HasKey(x=> x.Id );
            builder.Property(x => x.Id).ValueGeneratedNever();
            builder.Property(x => x.Title).HasMaxLength(100).IsRequired();
            builder.HasIndex(x => new {x.CustomerId, x.UpdatedAt});
            builder.HasIndex(x => x.ExpiresAt);
            builder.HasMany(x=>x.Messages).WithOne().HasForeignKey(x=>x.ConversationId).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(x => x.Summary).WithOne().HasForeignKey<AgentConversationSummary>(x => x.ConversationId).OnDelete(DeleteBehavior.Cascade);
        }
    }
    internal sealed class AgentConversationSummaryConfiguration : IEntityTypeConfiguration<AgentConversationSummary>
    {
        public void Configure(EntityTypeBuilder<AgentConversationSummary> builder)
        {
            builder.ToTable("agent_conversation_summaries");
            builder.HasKey(x => x.ConversationId);
            builder.Property(x => x.ConversationId).ValueGeneratedNever();
            builder.Property(x => x.Content).HasMaxLength(6000).IsRequired();
        }
    }

    internal sealed class AgentMemoryMessageConfiguration : IEntityTypeConfiguration<AgentMemoryMessage>
    {
        public void Configure(EntityTypeBuilder<AgentMemoryMessage> builder)
        {
            builder.ToTable("agent_messages");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id).ValueGeneratedNever();
            builder.Property(x => x.Role).HasMaxLength(20).IsRequired();
            builder.Property(x => x.Content).HasMaxLength(16000).IsRequired();
            builder.HasIndex(x => new { x.ConversationId, x.CreatedAt });
        }
    }

    internal sealed class AgentWorkflowStateConfiguration : IEntityTypeConfiguration<AgentWorkflowState>
    {
        public void Configure(EntityTypeBuilder<AgentWorkflowState> builder)
        {
            builder.ToTable("agent_workflow_states");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id).ValueGeneratedNever();
            builder.Property(x => x.ConfirmationHash).HasMaxLength(64).IsRequired();
            builder.HasIndex(x => x.ConfirmationHash).IsUnique();
            builder.Property(x => x.Payload).HasColumnType("jsonb").IsRequired();
            builder.Property(x => x.CartFingerprint).HasMaxLength(1000).IsRequired();
            builder.HasIndex(x => x.ExpiresAt);
        }
    }
    internal sealed class HumanApprovalRequestConfiguration : IEntityTypeConfiguration<HumanApprovalRequest>
    {
        public void Configure(EntityTypeBuilder<HumanApprovalRequest> builder)
        {
            builder.ToTable("human_approval_requests"); 
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id).ValueGeneratedNever();
            builder.Property(x => x.Action).HasMaxLength(80).IsRequired();
            builder.Property(x => x.Summary).HasMaxLength(2000).IsRequired();
            builder.Property(x => x.Status).HasMaxLength(30).IsRequired();
            builder.Property(x => x.DecidedBy).HasMaxLength(200);
            builder.Property(x => x.DecisionReason).HasMaxLength(1000);
            builder.Property(x => x.Error).HasMaxLength(2000);
            builder.HasIndex(x => new { x.CustomerId, x.Status, x.CreatedAt });
            builder.HasIndex(x => x.WorkflowStateId).IsUnique();
            builder.HasOne<AgentWorkflowState>().WithMany().HasForeignKey(x => x.WorkflowStateId).OnDelete(DeleteBehavior.Cascade);
        }
    }
}
