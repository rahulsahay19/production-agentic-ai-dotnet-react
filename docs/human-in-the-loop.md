# Module 14: Human-in-the-Loop Approval

Module 14 inserts a durable human control boundary before a high-risk commerce
action. The agent may search, update the cart, prepare checkout, and validate the
customer's confirmation code, but it cannot create the final order by itself.

## Approval lifecycle

1. `prepare_order` creates an expiring workflow state and confirmation code.
2. The customer explicitly confirms that code.
3. `place_order` now creates one persistent `pending` approval request instead
   of executing the transaction.
4. SSE emits an `approval` event and React renders an Approve/Reject card.
5. Approval revalidates expiry and the cart fingerprint, creates the order once,
   and records `executed`. Rejection records `rejected` and performs no order.

Requests and decisions survive API restarts in `human_approval_requests`. The
record includes the action, customer and workflow IDs, risk summary, timestamps,
actor, reason, order ID, and failure detail. Replaying approval is idempotent.

## API

- `GET /api/assistant/approvals`
- `GET /api/assistant/approvals/{id}`
- `POST /api/assistant/approvals/{id}/approve`
- `POST /api/assistant/approvals/{id}/reject`

Decision body:

```json
{ "actor": "demo-human-operator", "reason": "Reviewed cart and total" }
```

## Migration

After adding the approval entity and EF configuration during the Module 14
recording, generate the migration from the repository root:

```powershell
dotnet ef migrations add AddHumanApprovalWorkflow --project backend/NexaStore.Infrastructure --startup-project backend/NexaStore.Api
```

Inspect and commit the migration, designer, and model snapshot. Then, with
PostgreSQL/pgvector running, apply it:

```powershell
dotnet ef database update --project backend/NexaStore.Infrastructure --startup-project backend/NexaStore.Api --connection "Host=localhost;Port=5432;Database=nexastore;Username=nexastore;Password=NexaStore_Local_2026!"
```

For students or a secondary checkout where `AddHumanApprovalWorkflow` is already
committed, skip `migrations add` and run only `database update`. Merge or copy the
committed migration, designer, and model snapshot together; do not generate a
duplicate migration for the same model change.

## Demo

Add a product, ask the assistant to prepare checkout, provide an address, then
confirm the exact code. The assistant pauses with a high-risk approval card.
Demonstrate Reject first (no order), prepare again, and demonstrate Approve. The
card changes to `executed`, displays the order number, and the cart refreshes.

The demo identity is intentionally fixed for the course. Production systems must
derive the actor and customer from authenticated claims and enforce role-based
authorization on approval endpoints.
