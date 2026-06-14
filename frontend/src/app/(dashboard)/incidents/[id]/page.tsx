"use client";

import { useCallback, useEffect, useState } from "react";
import { useParams } from "next/navigation";
import Link from "next/link";
import { ArrowLeft, Bell, UserCheck, X } from "lucide-react";
import { incidentsApi } from "@/lib/api/incidents";
import { useAuthStore } from "@/lib/stores/authStore";
import { SeverityBadge } from "@/components/ui/badge";
import { IncidentStatusBadge } from "@/components/incidents/IncidentStatusBadge";
import { IncidentTimeline } from "@/components/incidents/IncidentTimeline";
import { INCIDENT_STATUSES, INCIDENT_STATUS_META, formatAge } from "@/components/incidents/incidentStatus";
import type { IncidentDetail, IncidentStatus } from "@/types/incident";
import { cn } from "@/lib/utils";

export default function IncidentDetailPage() {
  const params = useParams();
  const id = String(params.id);
  const user = useAuthStore((s) => s.user);

  const [detail, setDetail] = useState<IncidentDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [note, setNote] = useState("");

  const load = useCallback(async () => {
    try {
      setDetail(await incidentsApi.getById(id));
    } catch {
      setDetail(null);
    } finally {
      setLoading(false);
    }
  }, [id]);

  useEffect(() => {
    void load();
  }, [load]);

  async function changeStatus(status: IncidentStatus) {
    setBusy(true);
    try {
      await incidentsApi.updateStatus(id, status);
      await load();
    } finally {
      setBusy(false);
    }
  }

  async function assignToMe() {
    setBusy(true);
    try {
      const self = detail?.incident.assignedTo === user?.id;
      await incidentsApi.assign(id, self ? null : (user?.id ?? null));
      await load();
    } finally {
      setBusy(false);
    }
  }

  async function submitNote(e: React.FormEvent) {
    e.preventDefault();
    if (!note.trim()) return;
    setBusy(true);
    try {
      await incidentsApi.addNote(id, note.trim());
      setNote("");
      await load();
    } finally {
      setBusy(false);
    }
  }

  async function unlink(alertId: string) {
    setBusy(true);
    try {
      await incidentsApi.unlinkAlert(id, alertId);
      await load();
    } finally {
      setBusy(false);
    }
  }

  if (loading) {
    return <div className="h-40 rounded-xl border border-border bg-surface animate-pulse" />;
  }
  if (!detail) {
    return (
      <div className="space-y-4">
        <Link href="/incidents" className="inline-flex items-center gap-1 text-sm text-muted-foreground hover:text-foreground">
          <ArrowLeft className="h-4 w-4" /> Back to incidents
        </Link>
        <div className="rounded-xl border border-border bg-surface p-10 text-center text-sm text-muted-foreground">
          Incident not found.
        </div>
      </div>
    );
  }

  const inc = detail.incident;
  const assignedToMe = inc.assignedTo === user?.id;

  return (
    <div className="space-y-5 animate-fade-in">
      <Link href="/incidents" className="inline-flex items-center gap-1 text-sm text-muted-foreground hover:text-foreground">
        <ArrowLeft className="h-4 w-4" /> Back to incidents
      </Link>

      {/* Header */}
      <div className="rounded-xl border border-border bg-surface p-5">
        <div className="flex items-start justify-between gap-4">
          <div className="min-w-0 space-y-2">
            <div className="flex flex-wrap items-center gap-2">
              <IncidentStatusBadge status={inc.status} />
              <SeverityBadge severity={inc.severity} />
              <span className="text-xs text-muted-foreground">{formatAge(inc.createdAt)}</span>
            </div>
            <h1 className="text-xl font-bold leading-tight">{inc.title}</h1>
            {inc.description && <p className="text-sm text-muted-foreground">{inc.description}</p>}
          </div>
        </div>

        {/* Controls */}
        <div className="mt-4 flex flex-wrap items-center gap-2 border-t border-border pt-4">
          <span className="text-xs font-medium uppercase tracking-widest text-muted-foreground">Status</span>
          {INCIDENT_STATUSES.map((s) => (
            <button
              key={s}
              type="button"
              disabled={busy || inc.status === s}
              onClick={() => changeStatus(s)}
              className={cn(
                "rounded-md border px-3 py-1 text-xs font-medium transition-colors disabled:opacity-60",
                inc.status === s
                  ? INCIDENT_STATUS_META[s].badge
                  : "border-border text-muted-foreground hover:text-foreground hover:bg-border/50",
              )}
            >
              {INCIDENT_STATUS_META[s].label}
            </button>
          ))}

          <button
            type="button"
            disabled={busy}
            onClick={assignToMe}
            className="ml-auto inline-flex items-center gap-1.5 rounded-md border border-cyan-DEFAULT/40 bg-cyan-DEFAULT/5 px-3 py-1 text-xs font-medium text-cyan-DEFAULT transition-colors hover:bg-cyan-DEFAULT/10 disabled:opacity-60"
          >
            <UserCheck className="h-3.5 w-3.5" />
            {assignedToMe ? "Unassign me" : "Assign to me"}
          </button>
        </div>
        {inc.assignedToEmail && (
          <p className="mt-2 text-xs text-muted-foreground">
            Assigned to <span className="text-foreground">{inc.assignedToEmail}</span>
          </p>
        )}
      </div>

      <div className="grid grid-cols-1 gap-5 lg:grid-cols-2">
        {/* Linked alerts */}
        <div className="rounded-xl border border-border bg-surface p-5">
          <h2 className="mb-3 flex items-center gap-2 text-sm font-semibold uppercase tracking-widest text-muted-foreground">
            <Bell className="h-4 w-4" /> Linked alerts ({detail.alerts.length})
          </h2>
          {detail.alerts.length === 0 ? (
            <p className="text-sm text-muted-foreground">No alerts linked to this incident.</p>
          ) : (
            <ul className="space-y-2">
              {detail.alerts.map((a) => (
                <li key={a.id} className="flex items-start gap-2 rounded-lg border border-border bg-background p-2.5">
                  <SeverityBadge severity={a.severity} className="mt-0.5 shrink-0" />
                  <div className="min-w-0 flex-1">
                    <p className="truncate text-sm text-foreground">{a.title}</p>
                    <p className="text-[11px] text-muted-foreground">
                      {a.sourceIp && <span className="font-mono">{a.sourceIp}</span>} · {formatAge(a.createdAt)}
                    </p>
                  </div>
                  <button
                    type="button"
                    disabled={busy}
                    onClick={() => unlink(a.id)}
                    aria-label="Unlink alert"
                    className="shrink-0 rounded p-1 text-muted-foreground hover:bg-border hover:text-foreground disabled:opacity-50"
                  >
                    <X className="h-3.5 w-3.5" />
                  </button>
                </li>
              ))}
            </ul>
          )}
        </div>

        {/* Timeline + notes */}
        <div className="rounded-xl border border-border bg-surface p-5">
          <h2 className="mb-3 text-sm font-semibold uppercase tracking-widest text-muted-foreground">
            Timeline
          </h2>

          <form onSubmit={submitNote} className="mb-4 flex gap-2">
            <input
              type="text"
              value={note}
              onChange={(e) => setNote(e.target.value)}
              placeholder="Add a note…"
              className="flex-1 rounded-md border border-border bg-background px-3 py-1.5 text-sm placeholder:text-muted-foreground focus:outline-none focus:ring-1 focus:ring-cyan-DEFAULT"
            />
            <button
              type="submit"
              disabled={busy || !note.trim()}
              className="rounded-md bg-cyan-DEFAULT px-3 py-1.5 text-sm font-semibold text-background transition-opacity hover:opacity-90 disabled:opacity-50"
            >
              Add
            </button>
          </form>

          <IncidentTimeline entries={detail.timeline} />
        </div>
      </div>
    </div>
  );
}
