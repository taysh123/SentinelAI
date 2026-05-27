"use client";

import { useState } from "react";
import { useAlertStore } from "@/lib/stores/alertStore";
import { AlertRow } from "@/components/alerts/AlertRow";
import { ConnectionStatusIndicator } from "@/components/ui/connection-status";
import { cn } from "@/lib/utils";

type Tab = "live" | "historical";
type StatusFilter = "all" | "new" | "acknowledged" | "investigating" | "closed";

const STATUS_FILTERS: StatusFilter[] = ["all", "new", "acknowledged", "investigating", "closed"];
const SEVERITY_FILTERS = [
  { label: "All", value: 0 },
  { label: "Medium+", value: 40 },
  { label: "High+", value: 70 },
  { label: "Critical", value: 90 },
];

export default function AlertsPage() {
  const [tab, setTab] = useState<Tab>("live");
  const [statusFilter, setStatusFilter] = useState<StatusFilter>("all");
  const [minSeverity, setMinSeverity] = useState(0);

  const liveAlerts    = useAlertStore((s) => s.liveAlerts);
  const connStatus    = useAlertStore((s) => s.connectionStatus);

  const filtered = liveAlerts
    .filter((a) => statusFilter === "all" || a.status === statusFilter)
    .filter((a) => a.severity >= minSeverity);

  return (
    <div className="space-y-4 animate-fade-in">
      {/* Header */}
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-2xl font-bold">Alerts</h1>
          <p className="text-sm text-muted-foreground mt-0.5">
            Security alerts from the detection engine
          </p>
        </div>
        <ConnectionStatusIndicator status={connStatus} />
      </div>

      {/* Tabs */}
      <div className="flex gap-1 rounded-lg border border-border bg-surface p-1 w-fit">
        {(["live", "historical"] as Tab[]).map((t) => (
          <button
            key={t}
            type="button"
            onClick={() => setTab(t)}
            className={cn(
              "rounded-md px-4 py-1.5 text-sm font-medium capitalize transition-colors",
              tab === t
                ? "bg-border text-foreground"
                : "text-muted-foreground hover:text-foreground",
            )}
          >
            {t}
            {t === "live" && liveAlerts.length > 0 && (
              <span className="ml-1.5 rounded-full bg-cyan-DEFAULT/20 px-1.5 py-0.5 text-[10px] text-cyan-DEFAULT font-mono">
                {liveAlerts.length}
              </span>
            )}
          </button>
        ))}
      </div>

      {/* Filters */}
      <div className="flex flex-wrap items-center gap-2">
        <div className="flex gap-1">
          {STATUS_FILTERS.map((s) => (
            <button
              key={s}
              type="button"
              onClick={() => setStatusFilter(s)}
              className={cn(
                "rounded-md px-3 py-1 text-xs font-medium capitalize transition-colors",
                statusFilter === s
                  ? "bg-border text-foreground"
                  : "text-muted-foreground hover:text-foreground hover:bg-border/50",
              )}
            >
              {s}
            </button>
          ))}
        </div>

        <div className="ml-auto flex gap-1">
          {SEVERITY_FILTERS.map(({ label, value }) => (
            <button
              key={value}
              type="button"
              onClick={() => setMinSeverity(value)}
              className={cn(
                "rounded-md px-3 py-1 text-xs font-medium transition-colors",
                minSeverity === value
                  ? "bg-border text-foreground"
                  : "text-muted-foreground hover:text-foreground hover:bg-border/50",
              )}
            >
              {label}
            </button>
          ))}
        </div>
      </div>

      {/* Alert list */}
      {tab === "live" ? (
        <div className="space-y-1.5">
          {filtered.length === 0 ? (
            <div className="rounded-xl border border-border bg-surface p-10 text-center">
              <p className="text-sm text-muted-foreground">
                {connStatus === "connected"
                  ? "No alerts match your filters"
                  : "Waiting for connection…"}
              </p>
            </div>
          ) : (
            filtered.map((alert) => <AlertRow key={alert.id} alert={alert} />)
          )}
        </div>
      ) : (
        <div className="rounded-xl border border-border bg-surface p-10 text-center">
          <p className="text-sm text-muted-foreground">
            Historical view coming soon — use the live feed for now
          </p>
        </div>
      )}
    </div>
  );
}
