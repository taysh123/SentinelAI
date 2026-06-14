import type { Alert, AlertSummary, PagedResult } from "@/types";
import { request } from "./client";

export interface AlertsQuery {
  page?: number;
  pageSize?: number;
  status?: string;
  minSeverity?: number;
  agentId?: string;
}

export const alertsApi = {
  getAlerts: (query: AlertsQuery = {}) => {
    const params = new URLSearchParams();
    if (query.page)        params.set("page",        String(query.page));
    if (query.pageSize)    params.set("pageSize",    String(query.pageSize));
    if (query.status)      params.set("status",      query.status);
    if (query.minSeverity) params.set("minSeverity", String(query.minSeverity));
    if (query.agentId)     params.set("agentId",     query.agentId);
    const qs = params.toString();
    return request<PagedResult<Alert>>(`/api/v1/alerts${qs ? `?${qs}` : ""}`);
  },

  getSummary: () => request<AlertSummary>("/api/v1/alerts/summary"),

  // Returns AI-enriched alert when AI mode is ON; aiExplanation/aiNextSteps are null otherwise.
  getById: (id: string) => request<Alert>(`/api/v1/alerts/${id}`),

  updateStatus: (id: string, status: string) =>
    request<void>(`/api/v1/alerts/${id}/status`, {
      method: "PATCH",
      body: JSON.stringify({ status }),
    }),
};
