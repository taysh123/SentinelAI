"use client";

import { useEffect, useRef } from "react";
import type { HubConnection } from "@microsoft/signalr";
import { buildIncidentConnection } from "@/lib/signalr/incidentConnection";
import { useAuthStore } from "@/lib/stores/authStore";
import { useIncidentStore } from "@/lib/stores/incidentStore";
import { incidentsApi } from "@/lib/api/incidents";
import type { Incident } from "@/types/incident";

/**
 * Maintains the incident realtime connection: seeds the store with an initial fetch, then keeps
 * it live via IncidentCreated / IncidentUpdated. Mirrors useAlertHub.
 */
export function useIncidentHub() {
  const getToken = useAuthStore((s) => s.getAccessToken);
  const setIncidents = useIncidentStore((s) => s.setIncidents);
  const upsertIncident = useIncidentStore((s) => s.upsertIncident);
  const setStatus = useIncidentStore((s) => s.setConnectionStatus);
  const connRef = useRef<HubConnection | null>(null);

  useEffect(() => {
    if (!getToken()) {
      setStatus("disconnected");
      return;
    }

    // Initial load so the board is populated before/independent of live events.
    incidentsApi
      .list("all")
      .then((res) => setIncidents(res.items))
      .catch(() => {});

    const conn = buildIncidentConnection(getToken);
    connRef.current = conn;

    conn.on("IncidentCreated", (incident: Incident) => upsertIncident(incident));
    conn.on("IncidentUpdated", (incident: Incident) => upsertIncident(incident));

    conn.onreconnecting(() => setStatus("reconnecting"));
    conn.onreconnected(() => setStatus("connected"));
    conn.onclose(() => setStatus("disconnected"));

    setStatus("connecting");
    conn
      .start()
      .then(() => setStatus("connected"))
      .catch(() => setStatus("disconnected"));

    return () => {
      conn.stop();
      connRef.current = null;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);
}
