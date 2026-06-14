export type IncidentStatus = "open" | "investigating" | "resolved";

export interface Incident {
  id: string;
  title: string;
  description: string | null;
  severity: number;
  status: IncidentStatus;
  assignedTo: string | null;
  assignedToEmail: string | null;
  alertCount: number;
  mitreTechniques: string[];
  createdAt: string;
  updatedAt: string;
  resolvedAt: string | null;
}

export interface IncidentAlert {
  id: string;
  title: string;
  severity: number;
  status: string;
  sourceIp: string | null;
  createdAt: string;
}

export interface IncidentTimelineEntry {
  id: string;
  actorId: string | null;
  actorType: string;
  action: string;
  detail: string | null; // JSON string
  occurredAt: string;
}

export interface IncidentDetail {
  incident: Incident;
  alerts: IncidentAlert[];
  timeline: IncidentTimelineEntry[];
  rootCause: string | null;
  resolutionNotes: string | null;
}

export interface IncidentSummary {
  open: number;
  investigating: number;
  resolved: number;
  total: number;
}

export interface IncidentListResult {
  items: Incident[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}
