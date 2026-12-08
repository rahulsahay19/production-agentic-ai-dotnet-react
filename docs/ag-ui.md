# Module 15: AG-UI Agent Experiences

Module 15 turns NexaStore's typed SSE stream into a visible agent-run experience.
The customer no longer sees only a spinner followed by text: each response owns a
correlated run, exposes its current state, and presents the important orchestration
events that produced the answer.

## Run states

- `running` — the orchestrator or specialist is actively working.
- `waiting` — execution is paused for a human approval decision.
- `completed` — the run and evidence verification finished successfully.
- `failed` — the provider or agent pipeline returned an error.
- `cancelled` — the user stopped the run or rejected the pending action.

## Timeline events

The React `AgentRunTimeline` maps the existing SSE contract into structured UI
events:

| SSE event | Visible run step |
| --- | --- |
| `started` | Correlated run, agent, model, and response style |
| `handoff` | Orchestrator-to-specialist delegation |
| `governance` | JEV route, risk, and evidence requirement |
| `tool` | Tool name and user-friendly activity label |
| `approval` | Waiting-for-human state with the durable approval card |
| `verification` | Evidence verified or incomplete |
| `done` | Completed state and elapsed duration |
| `error` | Failed state with a safe error summary |

The timeline is collapsible, remains attached to its assistant message, and uses
semantic status colors and icons. Cancelling an active stream immediately changes
the run to `cancelled`. Approving a pending action resumes the UI state to
`completed`; rejecting it changes the state to `cancelled` without executing the
order.

## Durable resume

Pending approvals are still stored in PostgreSQL by Module 14. When the assistant
reopens, `GET /api/assistant/approvals` reconstructs a waiting run and its approval
card. The UI representation is therefore recoverable even though transient token
streaming events are not persisted.

## Protocol boundary

This module applies AG-UI architecture concepts using NexaStore's typed SSE
contract. It does not claim wire-level compatibility with a third-party AG-UI
SDK. Keeping the event adapter local makes the orchestration backend and UI easy
to understand before introducing external protocol dependencies.

## Demo sequence

1. Ask for an AI-ready laptop and expand the run timeline.
2. Point out orchestrator handoff, JEV judgment, live tool execution, verification,
   completion, and elapsed duration.
3. Start another request and press Stop to demonstrate cancellation.
4. Prepare and confirm an order; show the run enter `Waiting for human`.
5. Close and reopen Nexa AI to prove the pending action is recoverable.
6. Approve or reject and show the run transition to its terminal state.

## Persistence and migrations

Module 15 adds no EF Core entities or database migration. It consumes the durable
conversation, workflow, and approval records introduced in Modules 13 and 14.
