import type {
  Incident,
  IncidentDetail,
  IncidentListResult,
  IncidentStatus,
  IncidentSummary,
  IncidentTimelineEntry,
} from "@/types/incident";
import { request } from "./client";

export interface CreateIncidentInput {
  title: string;
  description?: string | null;
  severity?: number | null;
  alertIds?: string[];
}

export const incidentsApi = {
  list: (status?: IncidentStatus | "all", pageSize = 100) => {
    const params = new URLSearchParams({ pageSize: String(pageSize) });
    if (status && status !== "all") params.set("status", status);
    return request<IncidentListResult>(`/api/v1/incidents?${params.toString()}`);
  },

  getById: (id: string) => request<IncidentDetail>(`/api/v1/incidents/${id}`),

  getSummary: () => request<IncidentSummary>("/api/v1/incidents/summary"),

  create: (input: CreateIncidentInput) =>
    request<Incident>("/api/v1/incidents", {
      method: "POST",
      body: JSON.stringify(input),
    }),

  updateStatus: (id: string, status: IncidentStatus) =>
    request<Incident>(`/api/v1/incidents/${id}/status`, {
      method: "PATCH",
      body: JSON.stringify({ status }),
    }),

  assign: (id: string, userId: string | null) =>
    request<Incident>(`/api/v1/incidents/${id}/assign`, {
      method: "PATCH",
      body: JSON.stringify({ userId }),
    }),

  addNote: (id: string, text: string) =>
    request<IncidentTimelineEntry>(`/api/v1/incidents/${id}/notes`, {
      method: "POST",
      body: JSON.stringify({ text }),
    }),

  linkAlerts: (id: string, alertIds: string[]) =>
    request<Incident>(`/api/v1/incidents/${id}/alerts`, {
      method: "POST",
      body: JSON.stringify({ alertIds }),
    }),

  unlinkAlert: (id: string, alertId: string) =>
    request<Incident>(`/api/v1/incidents/${id}/alerts/${alertId}`, {
      method: "DELETE",
    }),
};
