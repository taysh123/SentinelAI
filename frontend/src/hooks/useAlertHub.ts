"use client";

import { useEffect, useRef } from "react";
import type { HubConnection } from "@microsoft/signalr";
import { buildAlertConnection } from "@/lib/signalr/alertConnection";
import { useAuthStore } from "@/lib/stores/authStore";
import { useAlertStore } from "@/lib/stores/alertStore";
import { alertsApi } from "@/lib/api/alerts";
import type { Alert } from "@/types";

const MIN_SEVERITY = 0;

export function useAlertHub() {
  const getToken = useAuthStore((s) => s.getAccessToken);
  const setAlerts    = useAlertStore((s) => s.setAlerts);
  const prependAlert = useAlertStore((s) => s.prependAlert);
  const upsertAlert  = useAlertStore((s) => s.upsertAlert);
  const setStatus    = useAlertStore((s) => s.setConnectionStatus);
  const connRef      = useRef<HubConnection | null>(null);

  useEffect(() => {
    // Don't attempt connection if there is no token — the hub requires auth.
    if (!getToken()) {
      setStatus("disconnected");
      return;
    }

    // Seed with recent alerts so the feed is populated immediately on load.
    alertsApi
      .getAlerts({ page: 1, pageSize: 50 })
      .then((res) => setAlerts(res.items))
      .catch(() => {});

    const conn = buildAlertConnection(getToken);
    connRef.current = conn;

    conn.on("ReceiveAlert", (alert: Alert) => prependAlert(alert));
    conn.on("AlertUpdated", (alert: Alert) => upsertAlert(alert));

    conn.onreconnecting(() => setStatus("reconnecting"));
    conn.onreconnected(async () => {
      setStatus("connected");
      await conn.invoke("SubscribeToAlerts", MIN_SEVERITY).catch(() => {});
    });
    conn.onclose(() => setStatus("disconnected"));

    setStatus("connecting");
    conn
      .start()
      .then(() => {
        setStatus("connected");
        return conn.invoke("SubscribeToAlerts", MIN_SEVERITY);
      })
      .catch(() => setStatus("disconnected"));

    return () => {
      conn.stop();
      connRef.current = null;
    };
  // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);
}
