"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import type { Alert } from "@/types";
import { SeverityBadge, StatusBadge } from "@/components/ui/badge";
import { AlertAiPanel } from "@/components/ai/AlertAiPanel";
import { alertsApi } from "@/lib/api/alerts";
import { incidentsApi } from "@/lib/api/incidents";
import { ChevronDown, ChevronRight, FileWarning } from "lucide-react";

interface AlertRowProps {
  alert: Alert;
}

function formatAge(iso: string): string {
  try {
    const diff = Date.now() - new Date(iso).getTime();
    const s = Math.floor(diff / 1000);
    if (s < 60)  return `${s}s ago`;
    const m = Math.floor(s / 60);
    if (m < 60)  return `${m}m ago`;
    const h = Math.floor(m / 60);
    if (h < 24)  return `${h}h ago`;
    return `${Math.floor(h / 24)}d ago`;
  } catch {
    return "—";
  }
}

export function AlertRow({ alert }: AlertRowProps) {
  const router                        = useRouter();
  const [expanded, setExpanded]       = useState(false);
  const [enriched, setEnriched]       = useState<Alert | null>(null);
  const [loadingAi, setLoadingAi]     = useState(false);
  const [creatingIncident, setCreatingIncident] = useState(false);

  async function handleCreateIncident(e: React.MouseEvent) {
    e.stopPropagation();
    setCreatingIncident(true);
    try {
      const incident = await incidentsApi.create({
        title: alert.title,
        description: alert.description,
        severity: alert.severity,
        alertIds: [alert.id],
      });
      router.push(`/incidents/${incident.id}`);
    } catch {
      setCreatingIncident(false);
    }
  }

  async function handleToggle() {
    if (expanded) {
      setExpanded(false);
      return;
    }

    setExpanded(true);

    // Fetch AI-enriched alert only on first expand
    if (!enriched) {
      setLoadingAi(true);
      try {
        const full = await alertsApi.getById(alert.id);
        setEnriched(full);
      } catch {
        // AI fetch failed — fall back to base alert
        setEnriched(alert);
      } finally {
        setLoadingAi(false);
      }
    }
  }

  const displayAlert = enriched ?? alert;

  return (
    <div className="rounded-lg border border-border bg-surface overflow-hidden transition-colors hover:border-border/80">
      {/* Summary row */}
      <button
        type="button"
        onClick={handleToggle}
        className="w-full flex items-start gap-3 px-4 py-3 text-left"
      >
        <SeverityBadge severity={alert.severity} className="mt-0.5 shrink-0" />

        <div className="flex-1 min-w-0 space-y-0.5">
          <p className="text-sm font-medium truncate text-foreground">{alert.title}</p>
          <p className="text-xs text-muted-foreground truncate">
            {alert.ruleName ?? alert.alertType}
            {alert.sourceIp && <> · <span className="font-mono">{alert.sourceIp}</span></>}
            {alert.sourceUser && <> · {alert.sourceUser}</>}
          </p>
        </div>

        <div className="flex flex-col items-end gap-1 shrink-0">
          <StatusBadge status={alert.status} />
          <span className="text-[10px] text-muted-foreground">{formatAge(alert.createdAt)}</span>
        </div>

        {expanded
          ? <ChevronDown className="h-4 w-4 text-muted-foreground shrink-0 mt-1" />
          : <ChevronRight className="h-4 w-4 text-muted-foreground shrink-0 mt-1" />}
      </button>

      {/* Expanded detail */}
      {expanded && (
        <div className="border-t border-border px-4 pb-4 pt-3 space-y-3">
          <p className="text-sm text-muted-foreground leading-relaxed">
            {alert.description}
          </p>

          {alert.mitreTechniques.length > 0 && (
            <div className="flex flex-wrap gap-1.5">
              {alert.mitreTechniques.map((t) => (
                <span
                  key={t}
                  className="rounded border border-border px-1.5 py-0.5 text-[10px] font-mono text-muted-foreground"
                >
                  {t}
                </span>
              ))}
            </div>
          )}

          {loadingAi ? (
            <div className="h-20 rounded-xl border border-border animate-pulse bg-muted/30" />
          ) : (
            <AlertAiPanel alert={displayAlert} />
          )}

          {/* Group this alert into a new incident */}
          <div className="flex justify-end pt-1">
            <button
              type="button"
              onClick={handleCreateIncident}
              disabled={creatingIncident}
              className="inline-flex items-center gap-1.5 rounded-md border border-border px-3 py-1.5 text-xs font-medium text-muted-foreground transition-colors hover:border-cyan-DEFAULT/40 hover:text-cyan-DEFAULT disabled:opacity-50"
            >
              <FileWarning className="h-3.5 w-3.5" />
              {creatingIncident ? "Creating incident…" : "Create incident"}
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
