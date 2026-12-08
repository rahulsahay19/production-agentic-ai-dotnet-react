export type AssistantRole = "user" | "assistant";
export type AssistantResponseStyle = "concise" | "balanced" | "detailed";

export type AssistantMessage = {
  id: string;
  role: AssistantRole;
  content: string;
  tools?: AssistantToolActivity[];
  handoff?: AgentHandoff;
  governance?: JevDecision;
  verification?: JevVerification;
  approval?: HumanApproval;
  run?: AgentRunView;
};

export type AgentRunStatus = "running" | "waiting" | "completed" | "failed" | "cancelled";
export type AgentRunEventKind =
  | "started"
  | "handoff"
  | "governance"
  | "tool"
  | "approval"
  | "verification"
  | "completed"
  | "failed"
  | "cancelled";

export type AgentRunEvent = {
  id: string;
  kind: AgentRunEventKind;
  label: string;
  detail?: string;
  status: "active" | "waiting" | "success" | "error" | "neutral";
};

export type AgentRunView = {
  requestId: string;
  agent: string;
  status: AgentRunStatus;
  startedAt: number;
  elapsedMs?: number;
  events: AgentRunEvent[];
};

export type AssistantToolActivity = { name: string; label: string };

export type AgentHandoff = {
  fromAgent: string;
  toAgent: string;
  intent: string;
  reasonCode: string;
};

export type JevDecision = {
  route: string;
  risk: string;
  evidenceRequirement: string;
  allowed: boolean;
  reasonCode: string;
  requiredTools: string[];
};

export type JevVerification = {
  passed: boolean;
  status: string;
  evidenceUsed: string[];
  missingEvidence: string[];
};

export type HumanApproval = {
  id: string;
  action: string;
  risk: string;
  status: "pending" | "approved" | "rejected" | "executed" | "failed" | "expired";
  summary: string;
  expiresAt: string;
  orderId?: string;
  orderNumber?: string;
  error?: string;
};

export type AssistantStatus = {
  enabled: boolean;
  provider: string;
  model: string;
  capabilities: string[];
  responseStyles: AssistantResponseStyle[];
};

export type ConversationDetail = {
  id: string;
  title: string;
  messages: { role: AssistantRole; content: string }[];
  updatedAt: string;
};
export type ConversationSummary = { id: string; title: string; updatedAt: string };

export type AssistantStreamEvent =
  | {
      type: "started";
      requestId: string;
      conversationId?: string;
      agent?: string;
      model: string;
      responseStyle: AssistantResponseStyle;
    }
  | { type: "delta"; sequence: number; content: string }
  | { type: "tool"; name: string; label: string }
  | ({ type: "handoff" } & AgentHandoff)
  | ({ type: "governance" } & JevDecision)
  | ({ type: "verification" } & JevVerification)
  | ({ type: "approval" } & HumanApproval)
  | { type: "done"; requestId: string; conversationId?: string; chunks: number; elapsedMs: number }
  | { type: "error"; message: string };
