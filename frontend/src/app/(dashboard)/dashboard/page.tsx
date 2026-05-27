"use client";

import { useAlertStore } from "@/lib/stores/alertStore";
import { AlertRow } from "@/components/alerts/AlertRow";
import { ConnectionStatusIndicator } from "@/components/ui/connection-status";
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

  const activeAlerts   = liveAlerts.filter((a) => a.status === "new" || a.status === "investigating");
  const criticalAlerts = liveAlerts.filter((a) => severityLevel(a.severity) === "critical");
  const recentFeed     = liveAlerts.slice(0, 10);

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
        <MetricCard label="Open Incidents" value="—" />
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
