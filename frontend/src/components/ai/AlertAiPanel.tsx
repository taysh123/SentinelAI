"use client";

import { useState } from "react";
import { ChevronDown, ChevronRight, Brain } from "lucide-react";
import { cn } from "@/lib/utils";
import type { Alert } from "@/types";

interface AlertAiPanelProps {
  alert: Alert;
}

export function AlertAiPanel({ alert }: AlertAiPanelProps) {
  const [expanded, setExpanded] = useState(true);

  if (!alert.aiExplanation) return null;

  return (
    <div className="rounded-xl border border-cyan-DEFAULT/30 bg-cyan-DEFAULT/5 overflow-hidden">
      {/* Header */}
      <button
        type="button"
        onClick={() => setExpanded((v) => !v)}
        className="w-full flex items-center gap-2 px-4 py-3 text-left hover:bg-cyan-DEFAULT/10 transition-colors"
      >
        <Brain className="h-4 w-4 text-cyan-DEFAULT shrink-0" />
        <span className="text-xs font-semibold uppercase tracking-widest text-cyan-DEFAULT flex-1">
          AI Analysis
        </span>
        <span className="text-[10px] text-muted-foreground border border-border rounded px-1.5 py-0.5">
          Powered by Claude
        </span>
        {expanded ? (
          <ChevronDown className="h-4 w-4 text-muted-foreground" />
        ) : (
          <ChevronRight className="h-4 w-4 text-muted-foreground" />
        )}
      </button>

      {/* Body */}
      {expanded && (
        <div className="px-4 pb-4 space-y-4 border-t border-cyan-DEFAULT/20">
          {/* Explanation */}
          <div className="pt-3">
            <p className="text-sm text-foreground leading-relaxed">
              {alert.aiExplanation}
            </p>
          </div>

          {/* Next steps */}
          {alert.aiNextSteps && alert.aiNextSteps.length > 0 && (
            <div className="space-y-2">
              <p className="text-xs font-semibold uppercase tracking-widest text-muted-foreground">
                Recommended next steps
              </p>
              <ol className="space-y-1.5">
                {alert.aiNextSteps.map((step, i) => (
                  <li key={i} className="flex gap-2.5 text-sm text-foreground">
                    <span
                      className={cn(
                        "mt-0.5 flex h-4 w-4 shrink-0 items-center justify-center rounded-full",
                        "bg-cyan-DEFAULT/20 text-[10px] font-bold text-cyan-DEFAULT tabular-nums",
                      )}
                    >
                      {i + 1}
                    </span>
                    <span className="leading-relaxed">{step}</span>
                  </li>
                ))}
              </ol>
            </div>
          )}
        </div>
      )}
    </div>
  );
}
