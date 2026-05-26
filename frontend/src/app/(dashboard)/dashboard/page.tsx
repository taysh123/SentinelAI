import type { Metadata } from "next";

export const metadata: Metadata = { title: "SOC Overview" };

function MetricCard({
  label,
  value,
  delta,
  accent,
}: {
  label: string;
  value: string | number;
  delta?: string;
  accent?: string;
}) {
  return (
    <div className="rounded-xl border border-border bg-surface p-5 space-y-1">
      <p className="text-xs font-medium uppercase tracking-widest text-muted-foreground">{label}</p>
      <p className={`text-3xl font-bold tabular-nums ${accent ?? "text-foreground"}`}>{value}</p>
      {delta && <p className="text-xs text-muted-foreground">{delta}</p>}
    </div>
  );
}

export default function DashboardPage() {
  return (
    <div className="space-y-6 animate-fade-in">
      <div>
        <h1 className="text-2xl font-bold">SOC Overview</h1>
        <p className="text-sm text-muted-foreground mt-1">Real-time security posture</p>
      </div>

      {/* Metric cards */}
      <div className="grid grid-cols-2 gap-4 lg:grid-cols-4">
        <MetricCard label="Active Alerts"   value="—"  accent="text-severity-high" />
        <MetricCard label="Open Incidents"  value="—"  accent="text-severity-critical" />
        <MetricCard label="Online Agents"   value="—"  accent="text-cyan-DEFAULT" />
        <MetricCard label="Events / Min"    value="—" />
      </div>

      {/* Live event feed placeholder */}
      <div className="rounded-xl border border-border bg-surface p-5">
        <h2 className="text-sm font-semibold uppercase tracking-widest text-muted-foreground mb-4">
          Live Event Feed
        </h2>
        <div className="space-y-2">
          {Array.from({ length: 5 }).map((_, i) => (
            <div key={i} className="h-8 rounded bg-muted animate-pulse" />
          ))}
        </div>
        <p className="mt-4 text-center text-xs text-muted-foreground">
          Connect to API to stream events
        </p>
      </div>
    </div>
  );
}
