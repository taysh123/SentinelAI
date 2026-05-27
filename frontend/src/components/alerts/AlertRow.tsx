import type { Alert } from "@/types";
import { SeverityBadge, StatusBadge } from "@/components/ui/badge";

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
  return (
    <div className="flex items-start gap-3 rounded-lg border border-border bg-surface px-4 py-3 hover:border-border/80 transition-colors">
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
    </div>
  );
}
