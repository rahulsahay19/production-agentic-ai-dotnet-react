# Module 13: Durable Agent Memory and State

Module 13 moves conversation ownership from the React browser to PostgreSQL.
The browser sends a conversation ID and the latest user turn; the API loads a
bounded, customer-isolated context before the orchestrator selects a specialist.

## Data model

- `agent_conversations` owns customer, title, lifetime, and timestamps.
- `agent_messages` stores bounded user and assistant turns.
- `agent_conversation_summaries` compacts older turns when the configured threshold is crossed.
- `agent_workflow_states` persists checkout state, cart fingerprints, expiry, and completed order IDs.

During the Module 13 implementation recording, generate the migration after the
model changes:

```powershell
dotnet ef migrations add AddAgentMemoryAndWorkflowState --project backend/NexaStore.Infrastructure --startup-project backend/NexaStore.Api
```

Inspect and commit both generated files and the model snapshot. Then apply it
from the repository root while PostgreSQL/pgvector is running:

```powershell
dotnet ef database update --project backend/NexaStore.Infrastructure --startup-project backend/NexaStore.Api --connection "Host=localhost;Port=5432;Database=nexastore;Username=nexastore;Password=NexaStore_Local_2026!"
```

Compose applies committed migrations automatically but does not create them.
Students using completed code run only `database update`. Visual Studio local
runs use the command above because startup migration application is disabled.

## Request contract

The first request omits `conversationId`. The `started` SSE event returns the new
ID. Later requests send that ID and only the latest user message:

```json
{
  "conversationId": "018f...",
  "messages": [{ "role": "user", "content": "Compare it with a cheaper option." }],
  "responseStyle": "balanced"
}
```

Conversation endpoints:

```text
GET    /api/assistant/conversations
GET    /api/assistant/conversations/{id}
DELETE /api/assistant/conversations/{id}
```

The React assistant stores only the conversation ID in local storage, reloads
the authoritative messages after refresh, and deletes server memory when the
user clears the conversation.

## Context and safety

Only the configured number of recent messages is passed verbatim. Older turns
are compacted into a deterministic summary explicitly labeled as untrusted
memory. Every request still receives a fresh JEV decision; memory never becomes
system instructions and never bypasses specialist tool permissions.

Checkout confirmation codes are never stored in plaintext. PostgreSQL stores a
SHA-256 hash, addresses, cart fingerprint, expiry, and final order ID. This lets
a prepared checkout survive an API restart while retaining expiration and
idempotent replay behavior.

## Demo

1. Ask for an available AI laptop.
2. Ask, `Compare it with a cheaper option.`
3. Add the first product to the cart.
4. Refresh the browser and reopen Nexa AI.
5. Confirm that the conversation is restored.
6. Prepare an order, restart the API, then confirm the persisted code.
