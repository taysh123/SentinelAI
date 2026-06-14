"use client";

import { useState } from "react";
import {
  ChevronDown,
  ChevronRight,
  Brain,
  FileText,
  ShieldAlert,
  Crosshair,
  ListChecks,
  Search,
} from "lucide-react";
import { cn } from "@/lib/utils";
import type { Alert } from "@/types";

interface AlertAiPanelProps {
  alert: Alert;
}

/** Section header: consistent Lucide icon + uppercase label. Hierarchy via weight/spacing. */
function SectionHeader({
  icon: Icon,
  label,
}: {
  icon: typeof FileText;
  label: string;
}) {
  return (
    <div className="flex items-center gap-2">
      <Icon className="h-3.5 w-3.5 shrink-0 text-cyan-DEFAULT" aria-hidden />
      <h4 className="text-xs font-semibold uppercase tracking-widest text-muted-foreground">
        {label}
      </h4>
    </div>
  );
}

/** Numbered list with tabular figures so step numbers don't shift width. */
function NumberedList({ items }: { items: string[] }) {
  return (
    <ol className="space-y-2">
      {items.map((step, i) => (
        <li key={i} className="flex gap-2.5 text-sm text-foreground">
          <span
            className={cn(
              "mt-0.5 flex h-5 w-5 shrink-0 items-center justify-center rounded-full",
              "bg-cyan-DEFAULT/15 text-[11px] font-bold tabular-nums text-cyan-DEFAULT",
            )}
          >
            {i + 1}
          </span>
          <span className="leading-relaxed">{step}</span>
        </li>
      ))}
    </ol>
  );
}

export function AlertAiPanel({ alert }: AlertAiPanelProps) {
  const [expanded, setExpanded] = useState(true);

  // Server-side guard is authoritative: no Summary means AI mode is OFF → render nothing.
  if (!alert.aiExplanation) return null;

  return (
    <div className="overflow-hidden rounded-xl border border-cyan-DEFAULT/30 bg-cyan-DEFAULT/5">
      {/* Header */}
      <button
        type="button"
        onClick={() => setExpanded((v) => !v)}
        aria-expanded={expanded}
        className="flex w-full items-center gap-2 px-4 py-3 text-left transition-colors hover:bg-cyan-DEFAULT/10"
      >
        <Brain className="h-4 w-4 shrink-0 text-cyan-DEFAULT" aria-hidden />
        <span className="flex-1 text-xs font-semibold uppercase tracking-widest text-cyan-DEFAULT">
          AI Analysis
        </span>
        <span className="rounded border border-border px-1.5 py-0.5 text-[10px] text-muted-foreground">
          Mock provider
        </span>
        {expanded ? (
          <ChevronDown className="h-4 w-4 text-muted-foreground" aria-hidden />
        ) : (
          <ChevronRight className="h-4 w-4 text-muted-foreground" aria-hidden />
        )}
      </button>

      {/* Body */}
      {expanded && (
        <div className="space-y-5 border-t border-cyan-DEFAULT/20 px-4 pb-5 pt-4">
          {/* Summary */}
          <section className="space-y-2">
            <SectionHeader icon={FileText} label="Summary" />
            <p className="text-sm leading-relaxed text-foreground">
              {alert.aiExplanation}
            </p>
          </section>

          {/* Risk Assessment */}
          {alert.aiRiskAssessment && (
            <section className="space-y-2 border-t border-border/60 pt-4">
              <SectionHeader icon={ShieldAlert} label="Risk Assessment" />
              <p className="text-sm leading-relaxed text-foreground">
                {alert.aiRiskAssessment}
              </p>
            </section>
          )}

          {/* MITRE Mapping */}
          {alert.aiMitreMapping && (
            <section className="space-y-2 border-t border-border/60 pt-4">
              <SectionHeader icon={Crosshair} label="MITRE ATT&CK Mapping" />
              <p className="text-sm leading-relaxed text-muted-foreground">
                {alert.aiMitreMapping}
              </p>
            </section>
          )}

          {/* Recommended Actions */}
          {alert.aiRecommendedActions && alert.aiRecommendedActions.length > 0 && (
            <section className="space-y-2.5 border-t border-border/60 pt-4">
              <SectionHeader icon={ListChecks} label="Recommended Actions" />
              <NumberedList items={alert.aiRecommendedActions} />
            </section>
          )}

          {/* Investigation Steps */}
          {alert.aiInvestigationSteps && alert.aiInvestigationSteps.length > 0 && (
            <section className="space-y-2.5 border-t border-border/60 pt-4">
              <SectionHeader icon={Search} label="Investigation Steps" />
              <NumberedList items={alert.aiInvestigationSteps} />
            </section>
          )}
        </div>
      )}
    </div>
  );
}
