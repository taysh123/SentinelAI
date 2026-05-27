"use client";

import { create } from "zustand";
import type { Alert } from "@/types";

export type ConnectionStatus = "connecting" | "connected" | "reconnecting" | "disconnected";

const MAX_LIVE_ALERTS = 500;

interface AlertState {
  liveAlerts: Alert[];
  connectionStatus: ConnectionStatus;
  prependAlert: (alert: Alert) => void;
  upsertAlert: (alert: Alert) => void;
  setConnectionStatus: (status: ConnectionStatus) => void;
}

export const useAlertStore = create<AlertState>()((set) => ({
  liveAlerts: [],
  connectionStatus: "disconnected",

  prependAlert: (alert) =>
    set((state) => ({
      liveAlerts: [alert, ...state.liveAlerts].slice(0, MAX_LIVE_ALERTS),
    })),

  upsertAlert: (alert) =>
    set((state) => {
      const idx = state.liveAlerts.findIndex((a) => a.id === alert.id);
      if (idx === -1) {
        return { liveAlerts: [alert, ...state.liveAlerts].slice(0, MAX_LIVE_ALERTS) };
      }
      const next = [...state.liveAlerts];
      next[idx] = alert;
      return { liveAlerts: next };
    }),

  setConnectionStatus: (status) => set({ connectionStatus: status }),
}));
