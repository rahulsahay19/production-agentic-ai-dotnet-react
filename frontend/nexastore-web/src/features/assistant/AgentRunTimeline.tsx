import {
  Bot,
  CheckCircle2,
  ChevronDown,
  CircleDashed,
  Clock3,
  Network,
  ShieldCheck,
  UserCheck,
  Wrench,
  XCircle,
} from "lucide-react";
import { useState } from "react";
import type { AgentRunEventKind, AgentRunStatus, AgentRunView } from "./types";

const statusLabel: Record<AgentRunStatus, string> = {
  running: "Agent is working",
  waiting: "Waiting for human",
  completed: "Run completed",
  failed: "Run failed",
  cancelled: "Run cancelled",
};

function EventIcon({ kind }: { kind: AgentRunEventKind }) {
  if (kind === "handoff") return <Network size={12} />;
  if (kind === "governance" || kind === "verification") return <ShieldCheck size={12} />;
  if (kind === "tool") return <Wrench size={12} />;
  if (kind === "approval") return <UserCheck size={12} />;
  if (kind === "completed") return <CheckCircle2 size={12} />;
  if (kind === "failed" || kind === "cancelled") return <XCircle size={12} />;
  return <Bot size={12} />;
}

export function AgentRunTimeline({ run }: { run: AgentRunView }) {
  const [expanded, setExpanded] = useState(true);
  const active = run.status === "running";
  const waiting = run.status === "waiting";

  return (
    <div className="mb-3 overflow-hidden rounded-xl border border-white/10 bg-ink-950/45" data-testid="agent-run-timeline">
      <button
        type="button"
        onClick={() => setExpanded((value) => !value)}
        className="flex w-full items-center gap-2 px-3 py-2 text-left"
        aria-expanded={expanded}
      >
        {active ? <CircleDashed className="animate-spin text-electric-300" size={14} /> :
          waiting ? <Clock3 className="text-amber-300" size={14} /> :
            run.status === "completed" ? <CheckCircle2 className="text-lime-300" size={14} /> :
              <XCircle className="text-rose-300" size={14} />}
        <span className="flex-1 text-[10px] font-black uppercase tracking-wider text-slate-300">
          {statusLabel[run.status]}
        </span>
        {run.elapsedMs !== undefined && (
          <span className="text-[9px] font-semibold text-slate-500">{(run.elapsedMs / 1000).toFixed(1)}s</span>
        )}
        <ChevronDown size={13} className={`text-slate-500 transition ${expanded ? "rotate-180" : ""}`} />
      </button>
      {expanded && (
        <div className="border-t border-white/7 px-3 py-2.5">
          <p className="mb-2 truncate text-[9px] uppercase tracking-wider text-slate-600" title={run.requestId}>
            {run.agent} · run {run.requestId.slice(0, 8)}
          </p>
          <ol className="space-y-2">
            {run.events.map((event, index) => (
              <li key={event.id} className="relative flex gap-2.5 text-[11px] leading-4">
                {index < run.events.length - 1 && <span className="absolute left-[5px] top-4 h-[calc(100%+2px)] w-px bg-white/8" />}
                <span className={`relative z-10 mt-0.5 grid size-3 shrink-0 place-items-center ${
                  event.status === "error" ? "text-rose-300" : event.status === "waiting" ? "text-amber-300" :
                    event.status === "success" ? "text-lime-300" : "text-electric-300"
                }`}><EventIcon kind={event.kind} /></span>
                <span>
                  <span className="font-semibold text-slate-300">{event.label}</span>
                  {event.detail && <span className="block text-[10px] text-slate-500">{event.detail}</span>}
                </span>
              </li>
            ))}
          </ol>
        </div>
      )}
    </div>
  );
}
