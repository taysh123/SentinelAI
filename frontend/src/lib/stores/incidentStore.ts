"use client";

import { create } from "zustand";
import type { Incident, IncidentSummary } from "@/types/incident";
import type { ConnectionStatus } from "./alertStore";

interface IncidentState {
  incidents: Incident[];
  summary: IncidentSummary;
  connectionStatus: ConnectionStatus;
  setIncidents: (incidents: Incident[]) => void;
  upsertIncident: (incident: Incident) => void;
  setSummary: (summary: IncidentSummary) => void;
  setConnectionStatus: (status: ConnectionStatus) => void;
}

const EMPTY_SUMMARY: IncidentSummary = { open: 0, investigating: 0, resolved: 0, total: 0 };

function recompute(incidents: Incident[]): IncidentSummary {
  return {
    open: incidents.filter((i) => i.status === "open").length,
    investigating: incidents.filter((i) => i.status === "investigating").length,
    resolved: incidents.filter((i) => i.status === "resolved").length,
    total: incidents.length,
  };
}

export const useIncidentStore = create<IncidentState>()((set) => ({
  incidents: [],
  summary: EMPTY_SUMMARY,
  connectionStatus: "disconnected",

  setIncidents: (incidents) => set({ incidents, summary: recompute(incidents) }),

  upsertIncident: (incident) =>
    set((state) => {
      const idx = state.incidents.findIndex((i) => i.id === incident.id);
      const next =
        idx === -1
          ? [incident, ...state.incidents]
          : state.incidents.map((i) => (i.id === incident.id ? incident : i));
      return { incidents: next, summary: recompute(next) };
    }),

  setSummary: (summary) => set({ summary }),
  setConnectionStatus: (status) => set({ connectionStatus: status }),
}));
