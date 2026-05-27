export type AlertStatus =
  | "new"
  | "acknowledged"
  | "investigating"
  | "closed"
  | "false_positive";

export interface Alert {
  id: string;
  ruleId: string | null;
  ruleName: string | null;
  agentId: string;
  alertType: string;
  title: string;
  description: string;
  severity: number;
  threatScore: number | null;
  mitreTechniques: string[];
  status: AlertStatus;
  fingerprint: string;
  deduplicatedCount: number;
  sourceIp: string | null;
  sourceUser: string | null;
  createdAt: string;
}

export interface AlertSummary {
  new: number;
  acknowledged: number;
  investigating: number;
  closed: number;
  total: number;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}
