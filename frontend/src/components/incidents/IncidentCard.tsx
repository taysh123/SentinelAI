"use client";

import Link from "next/link";
import { Bell, User as UserIcon } from "lucide-react";
import { SeverityBadge } from "@/components/ui/badge";
import type { Incident } from "@/types/incident";
import { formatAge } from "./incidentStatus";

export function IncidentCard({ incident }: { incident: Incident }) {
  return (
    <Link
      href={`/incidents/${incident.id}`}
      className="block rounded-lg border border-border bg-background p-3 transition-colors hover:border-cyan-DEFAULT/40 hover:bg-surface"
    >
      <div className="flex items-start justify-between gap-2">
        <p className="text-sm font-medium leading-snug text-foreground line-clamp-2">
          {incident.title}
        </p>
        <SeverityBadge severity={incident.severity} className="mt-0.5 shrink-0" />
      </div>

      <div className="mt-2 flex items-center gap-3 text-[11px] text-muted-foreground">
        <span className="inline-flex items-center gap-1">
          <Bell className="h-3 w-3" aria-hidden />
          {incident.alertCount} {incident.alertCount === 1 ? "alert" : "alerts"}
        </span>
        <span>{formatAge(incident.createdAt)}</span>
        {incident.assignedToEmail && (
          <span className="ml-auto inline-flex items-center gap-1 truncate" title={incident.assignedToEmail}>
            <UserIcon className="h-3 w-3 shrink-0" aria-hidden />
            <span className="max-w-[120px] truncate">{incident.assignedToEmail}</span>
          </span>
        )}
      </div>

      {incident.mitreTechniques.length > 0 && (
        <div className="mt-2 flex flex-wrap gap-1">
          {incident.mitreTechniques.slice(0, 4).map((t) => (
            <span
              key={t}
              className="rounded border border-border px-1 py-0.5 text-[9px] font-mono text-muted-foreground"
            >
              {t}
            </span>
          ))}
        </div>
      )}
    </Link>
  );
}
