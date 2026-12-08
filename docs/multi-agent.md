# Module 12: Governed Multi-Agent System

Module 12 evolves NexaStore from one broad Support & Shopping Agent into a
hub-and-spoke multi-agent system. The NexaStore Orchestrator selects one
specialist, publishes a typed handoff, and delegates execution to the shared
Module 11 harness.

## Architecture

```mermaid
flowchart LR
    U[User] --> O[NexaStore Orchestrator]
    O -->|shopping| S[Sales Agent]
    O -->|specifications| P[Product Agent]
    O -->|troubleshooting| T[Support Agent]
    O -->|policy| Y[Policy Agent]
    O -->|enterprise| E[Enterprise Agent]
    O -->|cart and checkout| C[Commerce Operations Agent]
    S --> H[Shared Agent Harness]
    P --> H
    T --> H
    Y --> H
    E --> H
    C --> H
    H --> J[JEV]
    H --> M[MCP tools]
    H --> L[OpenAI or Ollama]
```

The orchestrator is deterministic and does not make an additional model call.
This keeps routing predictable, inexpensive, testable, and safe. The selected
specialist still uses the LLM for the delegated task.

## Specialist capability matrix

| Specialist | Responsibility | Allowed tools |
|---|---|---|
| Sales | Requirements, recommendations, price, availability | Product search/details, categories, inventory, knowledge |
| Product | Specifications, comparisons, compatibility, catalogue facts | Product search/details, categories, inventory, knowledge |
| Support | Troubleshooting, setup, support guidance | Product search/details, knowledge |
| Policy | Returns, warranty, shipping, cancellation, programs | Knowledge only |
| Enterprise | Workstations, deployment, security, procurement | Product search/details, inventory, knowledge |
| Commerce Operations | Cart reads/writes, checkout preview, confirmed order placement | Product search/details, inventory, cart mutations, prepare/place order |

The MCP server publishes read-only tools plus locally guarded demo-customer
commerce tools, but the harness passes a
specialist only the intersection of discovered tools and that specialist's
allowlist. The Policy Agent, for example, cannot inspect inventory simply
because the MCP server exposes it.

## Routing policy

Routing priority is intentionally deterministic:

1. Policy and customer-program language
2. Troubleshooting and setup language
3. Enterprise, deployment, and procurement language
4. Specification and comparison language
5. Sales and recommendation default

Cart, checkout, and order-confirmation language is evaluated before those
routes and delegated to Commerce Operations.

A bare 32-character confirmation code also routes to Commerce Operations when a
recent assistant turn issued a confirmation code. Without that trusted
conversation context, arbitrary hexadecimal text is not treated as transaction
authorization.

The latest user message determines the route. Every route returns an agent ID,
intent, and safe reason code; it does not expose model chain-of-thought.

## Handoff contract

Before specialist execution, the streaming endpoint publishes:

```text
event: handoff
data: {
  "fromAgent": "NexaStore Orchestrator",
  "toAgent": "NexaStore Policy Agent",
  "intent": "policy-and-customer-programs",
  "reasonCode": "policy-intent-detected"
}
```

The React assistant renders this handoff above the JEV and evidence badges. The
handoff is operational metadata; the final customer answer remains one
consolidated specialist response.

## Governance

The multi-agent layer does not bypass earlier safeguards:

- the orchestrator performs at most one handoff;
- specialists cannot delegate to peers or recursively invoke the orchestrator;
- every specialist executes through the shared harness;
- harness time, context, tool, and iteration budgets remain active;
- JEV still determines evidence requirements and blocks unsupported writes;
- post-run verification still checks observed tools and citations; and
- specialist tool permissions follow least privilege.

Cart additions, quantity changes, and removals require explicit requests. Order
placement is a two-turn transaction: `prepare_order` returns an expiring code
and exact totals; only a later explicit confirmation can call `place_order`.
The confirmation record fingerprints the cart and makes code replay idempotent.
Cancellation, refunds, and account mutation remain blocked.

## Cart persistence and EF migration

The Commerce Operations Agent exposed an EF Core key-generation edge case when
an order cleared an existing cart and a later request added a new item to that
same cart. `CartItem` creates its GUID in the domain constructor, but EF's
default generated-key convention could interpret a newly discovered child with
a non-default GUID as an existing row. EF then issued an `UPDATE` instead of an
`INSERT`; zero affected rows produced `DbUpdateConcurrencyException`.

`CartItemConfiguration` now explicitly declares that the application supplies
the key:

```csharp
builder.HasKey(item => item.Id);
builder.Property(item => item.Id).ValueGeneratedNever();
```

During the original Module 12 implementation, generate the migration after the
mapping change:

```powershell
dotnet ef migrations add FixCartItemKeyGeneration --project backend/NexaStore.Infrastructure --startup-project backend/NexaStore.Api
```

The resulting committed migration is:

```text
20261114195716_FixCartItemKeyGeneration
```

Its `Up()` and `Down()` methods are intentionally empty. The PostgreSQL column
does not change; the migration synchronizes EF model metadata and migration
history. The runtime behavior changes when the API is rebuilt with the updated
configuration. Do not generate another migration for this fix in a second
checkout—copy or merge the committed migration files and model snapshot.

After inspecting and committing the generated files and model snapshot, apply
the migration. In a student or secondary checkout where it already exists, skip
`migrations add`. With PostgreSQL/pgvector running, apply all committed
migrations from the repository root:

```powershell
dotnet ef database update --project backend/NexaStore.Infrastructure --startup-project backend/NexaStore.Api --connection "Host=localhost;Port=5432;Database=nexastore;Username=nexastore;Password=NexaStore_Local_2026!"
```

Docker Compose applies the committed migration automatically because the API
container sets `Database__ApplyMigrationsOnStartup=true`. The Visual Studio
profile keeps that setting disabled, so use the command above before running the
API locally. Docker does not generate migration source files.

AI cart mutations also execute in a fresh dependency-injection scope, retry one
optimistic-concurrency conflict, and deduplicate identical parallel
`add_to_cart` calls within one agent request. These runtime safeguards complement
the key-generation correction; they do not replace it.

## Configuration

```json
"MultiAgent": {
  "Enabled": true,
  "OrchestratorName": "NexaStore Orchestrator",
  "MaximumHandoffs": 1
}
```

Set `MultiAgent:Enabled` to `false` to fall back to the Module 11 single-agent
entry point while retaining the shared harness.

## Inspect the system

```powershell
Invoke-RestMethod http://localhost:5175/api/assistant/agents
```

The profile exposes the orchestrator, handoff limit, specialist identities,
roles, and effective tool allowlists.

## Demo prompts

```text
Recommend an available laptop for local LLM development.
Compare the RAM and VRAM specifications of the AI laptops.
My docking station is not working. What should I check?
Summarize the NexaStore return policy and cite the source.
We need an enterprise workstation deployment plan for our engineering team.
Add one NexaBook AI Studio 16 to my cart.
```

These prompts should route respectively to Sales, Product, Support, Policy, and
Enterprise, and Commerce Operations. The UI displays the orchestrator-to-specialist handoff for each.

## Module boundary

This module performs one stateless specialist handoff per request. It does not
yet add durable conversation memory, shared agent state, resumable workflows,
human approvals, or parallel specialist collaboration. Those concerns remain
separate modules so ownership, consistency, and safety are explicit.
