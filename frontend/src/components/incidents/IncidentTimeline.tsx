"use client";

import {
  CirclePlus,
  ArrowRightLeft,
  UserCheck,
  UserX,
  Link2,
  Unlink,
  MessageSquare,
  Dot,
} from "lucide-react";
import type { IncidentTimelineEntry } from "@/types/incident";
import { formatAge } from "./incidentStatus";

const ACTION_META: Record<string, { icon: typeof Dot; label: string }> = {
  created:        { icon: CirclePlus,     label: "Incident created" },
  status_changed: { icon: ArrowRightLeft, label: "Status changed" },
  assigned:       { icon: UserCheck,      label: "Assigned" },
  unassigned:     { icon: UserX,          label: "Unassigned" },
  alerts_linked:  { icon: Link2,          label: "Alerts linked" },
  alert_unlinked: { icon: Unlink,         label: "Alert unlinked" },
  note:           { icon: MessageSquare,  label: "Note" },
};

function describe(entry: IncidentTimelineEntry): string {
  if (!entry.detail) return ACTION_META[entry.action]?.label ?? entry.action;
  try {
    const d = JSON.parse(entry.detail) as Record<string, unknown>;
    switch (entry.action) {
      case "status_changed": return `Status: ${d.from} → ${d.to}`;
      case "note":           return String(d.text ?? "");
      case "created":        return `Created "${d.title}" (${d.alertCount} alerts)`;
      case "assigned":       return "Assigned to an analyst";
      default:               return ACTION_META[entry.action]?.label ?? entry.action;
    }
  } catch {
    return ACTION_META[entry.action]?.label ?? entry.action;
  }
}

export function IncidentTimeline({ entries }: { entries: IncidentTimelineEntry[] }) {
  if (entries.length === 0) {
    return <p className="text-sm text-muted-foreground">No activity yet.</p>;
  }

  return (
    <ol className="space-y-3">
      {[...entries].reverse().map((entry) => {
        const Icon = ACTION_META[entry.action]?.icon ?? Dot;
        const isNote = entry.action === "note";
        return (
          <li key={entry.id} className="flex gap-3">
            <span className="mt-0.5 flex h-6 w-6 shrink-0 items-center justify-center rounded-full border border-border bg-surface">
              <Icon className="h-3.5 w-3.5 text-muted-foreground" aria-hidden />
            </span>
            <div className="min-w-0 flex-1">
              <p className={isNote ? "text-sm text-foreground" : "text-sm text-muted-foreground"}>
                {describe(entry)}
              </p>
              <p className="text-[11px] text-muted-foreground">{formatAge(entry.occurredAt)}</p>
            </div>
          </li>
        );
      })}
    </ol>
  );
}
