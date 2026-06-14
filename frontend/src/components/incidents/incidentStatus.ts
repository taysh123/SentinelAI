import type { IncidentStatus } from "@/types/incident";

export const INCIDENT_STATUSES: IncidentStatus[] = ["open", "investigating", "resolved"];

export const INCIDENT_STATUS_META: Record<
  IncidentStatus,
  { label: string; badge: string; column: string; dot: string }
> = {
  open: {
    label: "Open",
    badge: "bg-cyan-DEFAULT/10 text-cyan-DEFAULT border-cyan-DEFAULT/30",
    column: "border-cyan-DEFAULT/30",
    dot: "bg-cyan-DEFAULT",
  },
  investigating: {
    label: "Investigating",
    badge: "bg-amber-500/10 text-amber-400 border-amber-500/30",
    column: "border-amber-500/30",
    dot: "bg-amber-400",
  },
  resolved: {
    label: "Resolved",
    badge: "bg-emerald-500/10 text-emerald-400 border-emerald-500/30",
    column: "border-emerald-500/30",
    dot: "bg-emerald-400",
  },
};

export function formatAge(iso: string): string {
  try {
    const diff = Date.now() - new Date(iso).getTime();
    const s = Math.floor(diff / 1000);
    if (s < 60) return `${s}s ago`;
    const m = Math.floor(s / 60);
    if (m < 60) return `${m}m ago`;
    const h = Math.floor(m / 60);
    if (h < 24) return `${h}h ago`;
    return `${Math.floor(h / 24)}d ago`;
  } catch {
    return "—";
  }
}
