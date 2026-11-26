using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexaStore.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SyncAgentMemoryAndWorkflowState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_agent_conversation_summaries_agent_conversations_Conversati~",
                table: "agent_conversation_summaries");

            migrationBuilder.DropForeignKey(
                name: "FK_agent_messages_agent_conversations_ConversationId",
                table: "agent_messages");

            migrationBuilder.DropPrimaryKey(
                name: "PK_agent_conversations",
                table: "agent_conversations");

            migrationBuilder.RenameTable(
                name: "agent_conversations",
                newName: "agent_conversation");

            migrationBuilder.RenameIndex(
                name: "IX_agent_conversations_ExpiresAt",
                table: "agent_conversation",
                newName: "IX_agent_conversation_ExpiresAt");

            migrationBuilder.RenameIndex(
                name: "IX_agent_conversations_CustomerId_UpdatedAt",
                table: "agent_conversation",
                newName: "IX_agent_conversation_CustomerId_UpdatedAt");

            migrationBuilder.AddPrimaryKey(
                name: "PK_agent_conversation",
                table: "agent_conversation",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_agent_conversation_summaries_agent_conversation_Conversatio~",
                table: "agent_conversation_summaries",
                column: "ConversationId",
                principalTable: "agent_conversation",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_agent_messages_agent_conversation_ConversationId",
                table: "agent_messages",
                column: "ConversationId",
                principalTable: "agent_conversation",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_agent_conversation_summaries_agent_conversation_Conversatio~",
                table: "agent_conversation_summaries");

            migrationBuilder.DropForeignKey(
                name: "FK_agent_messages_agent_conversation_ConversationId",
                table: "agent_messages");

            migrationBuilder.DropPrimaryKey(
                name: "PK_agent_conversation",
                table: "agent_conversation");

            migrationBuilder.RenameTable(
                name: "agent_conversation",
                newName: "agent_conversations");

            migrationBuilder.RenameIndex(
                name: "IX_agent_conversation_ExpiresAt",
                table: "agent_conversations",
                newName: "IX_agent_conversations_ExpiresAt");

            migrationBuilder.RenameIndex(
                name: "IX_agent_conversation_CustomerId_UpdatedAt",
                table: "agent_conversations",
                newName: "IX_agent_conversations_CustomerId_UpdatedAt");

            migrationBuilder.AddPrimaryKey(
                name: "PK_agent_conversations",
                table: "agent_conversations",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_agent_conversation_summaries_agent_conversations_Conversati~",
                table: "agent_conversation_summaries",
                column: "ConversationId",
                principalTable: "agent_conversations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_agent_messages_agent_conversations_ConversationId",
                table: "agent_messages",
                column: "ConversationId",
                principalTable: "agent_conversations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
