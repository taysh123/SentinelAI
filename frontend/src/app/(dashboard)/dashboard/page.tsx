"use client";

import Link from "next/link";
import { useAlertStore } from "@/lib/stores/alertStore";
import { useIncidentStore } from "@/lib/stores/incidentStore";
import { AlertRow } from "@/components/alerts/AlertRow";
import { ConnectionStatusIndicator } from "@/components/ui/connection-status";
import { INCIDENT_STATUS_META } from "@/components/incidents/incidentStatus";
import { severityLevel } from "@/lib/severity";

function MetricCard({
  label,
  value,
  accent,
}: {
  label: string;
  value: string | number;
  accent?: string;
}) {
  return (
    <div className="rounded-xl border border-border bg-surface p-5 space-y-1">
      <p className="text-xs font-medium uppercase tracking-widest text-muted-foreground">{label}</p>
      <p className={`text-3xl font-bold tabular-nums ${accent ?? "text-foreground"}`}>{value}</p>
    </div>
  );
}

export default function DashboardPage() {
  const liveAlerts = useAlertStore((s) => s.liveAlerts);
  const connStatus = useAlertStore((s) => s.connectionStatus);
  const incidentSummary = useIncidentStore((s) => s.summary);

  const activeAlerts   = liveAlerts.filter((a) => a.status === "new" || a.status === "investigating");
  const criticalAlerts = liveAlerts.filter((a) => severityLevel(a.severity) === "critical");
  const recentFeed     = liveAlerts.slice(0, 10);
  const openIncidents  = incidentSummary.open + incidentSummary.investigating;

  return (
    <div className="space-y-6 animate-fade-in">
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-2xl font-bold">SOC Overview</h1>
          <p className="text-sm text-muted-foreground mt-1">Real-time security posture</p>
        </div>
        <ConnectionStatusIndicator status={connStatus} />
      </div>

      {/* Metric cards */}
      <div className="grid grid-cols-2 gap-4 lg:grid-cols-4">
        <MetricCard
          label="Active Alerts"
          value={activeAlerts.length || "—"}
          accent={activeAlerts.length > 0 ? "text-severity-high" : undefined}
        />
        <MetricCard
          label="Critical"
          value={criticalAlerts.length || "—"}
          accent={criticalAlerts.length > 0 ? "text-severity-critical" : undefined}
        />
        <MetricCard
          label="Live Feed"
          value={liveAlerts.length || "—"}
          accent="text-cyan-DEFAULT"
        />
        <MetricCard
          label="Open Incidents"
          value={openIncidents || "—"}
          accent={openIncidents > 0 ? "text-severity-high" : undefined}
        />
      </div>

      {/* Incident status widget */}
      <div className="rounded-xl border border-border bg-surface p-5">
        <div className="mb-4 flex items-center justify-between">
          <h2 className="text-sm font-semibold uppercase tracking-widest text-muted-foreground">
            Incidents by Status
          </h2>
          <Link href="/incidents" className="text-xs text-cyan-DEFAULT hover:underline">
            View board →
          </Link>
        </div>
        <div className="grid grid-cols-3 gap-4">
          {(["open", "investigating", "resolved"] as const).map((status) => {
            const meta = INCIDENT_STATUS_META[status];
            return (
              <div key={status} className="rounded-lg border border-border bg-background p-4">
                <div className="flex items-center gap-2">
                  <span className={`h-2 w-2 rounded-full ${meta.dot}`} aria-hidden />
                  <span className="text-xs uppercase tracking-wider text-muted-foreground">{meta.label}</span>
                </div>
                <p className="mt-1 text-2xl font-bold tabular-nums">{incidentSummary[status] || 0}</p>
              </div>
            );
          })}
        </div>
      </div>

      {/* Live event feed */}
      <div className="rounded-xl border border-border bg-surface p-5">
        <div className="flex items-center justify-between mb-4">
          <h2 className="text-sm font-semibold uppercase tracking-widest text-muted-foreground">
            Live Alert Feed
          </h2>
          <ConnectionStatusIndicator status={connStatus} />
        </div>

        {recentFeed.length === 0 ? (
          <div className="space-y-2">
            {Array.from({ length: 5 }).map((_, i) => (
              <div key={i} className="h-14 rounded bg-muted animate-pulse" />
            ))}
            <p className="mt-4 text-center text-xs text-muted-foreground">
              {connStatus === "connected"
                ? "Waiting for incoming alerts…"
                : "Connecting to alert stream…"}
            </p>
          </div>
        ) : (
          <div className="space-y-1.5">
            {recentFeed.map((alert) => (
              <AlertRow key={alert.id} alert={alert} />
            ))}
          </div>
        )}
      </div>
    </div>
  );
}
