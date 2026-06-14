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
  // Phase 5B: AI analysis — only present on single-alert GET, null when AI mode is OFF
  aiExplanation?: string | null;        // Summary
  aiRiskAssessment?: string | null;
  aiMitreMapping?: string | null;
  aiRecommendedActions?: string[] | null;
  aiInvestigationSteps?: string[] | null;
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
