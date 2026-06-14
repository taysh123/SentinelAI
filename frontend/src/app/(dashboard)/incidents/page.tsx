"use client";

import { useMemo } from "react";
import { useIncidentStore } from "@/lib/stores/incidentStore";
import { ConnectionStatusIndicator } from "@/components/ui/connection-status";
import { IncidentCard } from "@/components/incidents/IncidentCard";
import { INCIDENT_STATUSES, INCIDENT_STATUS_META } from "@/components/incidents/incidentStatus";
import { cn } from "@/lib/utils";

export default function IncidentsPage() {
  const incidents = useIncidentStore((s) => s.incidents);
  const connStatus = useIncidentStore((s) => s.connectionStatus);

  const columns = useMemo(() => {
    const sorted = [...incidents].sort((a, b) => b.severity - a.severity);
    return INCIDENT_STATUSES.map((status) => ({
      status,
      items: sorted.filter((i) => i.status === status),
    }));
  }, [incidents]);

  return (
    <div className="flex h-full flex-col gap-4 animate-fade-in">
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-2xl font-bold">Incidents</h1>
          <p className="mt-0.5 text-sm text-muted-foreground">
            Group related alerts and work them open → investigating → resolved
          </p>
        </div>
        <ConnectionStatusIndicator status={connStatus} />
      </div>

      {/* Kanban board */}
      <div className="grid flex-1 grid-cols-1 gap-4 md:grid-cols-3">
        {columns.map(({ status, items }) => {
          const meta = INCIDENT_STATUS_META[status];
          return (
            <section
              key={status}
              className={cn(
                "flex min-h-0 flex-col rounded-xl border bg-surface",
                meta.column,
              )}
            >
              <header className="flex items-center gap-2 border-b border-border px-4 py-3">
                <span className={cn("h-2 w-2 rounded-full", meta.dot)} aria-hidden />
                <h2 className="text-sm font-semibold uppercase tracking-widest text-foreground">
                  {meta.label}
                </h2>
                <span className="ml-auto rounded-full bg-border px-2 py-0.5 text-xs font-mono text-muted-foreground tabular-nums">
                  {items.length}
                </span>
              </header>

              <div className="flex-1 space-y-2 overflow-y-auto p-3">
                {items.length === 0 ? (
                  <p className="px-1 py-6 text-center text-xs text-muted-foreground">
                    {connStatus === "connected" ? "No incidents" : "Connecting…"}
                  </p>
                ) : (
                  items.map((incident) => (
                    <IncidentCard key={incident.id} incident={incident} />
                  ))
                )}
              </div>
            </section>
          );
        })}
      </div>
    </div>
  );
}
