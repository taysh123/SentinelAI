import { cn } from "@/lib/utils";
import { severityBg, severityLabel } from "@/lib/severity";

interface SeverityBadgeProps {
  severity: number;
  className?: string;
}

export function SeverityBadge({ severity, className }: SeverityBadgeProps) {
  return (
    <span
      className={cn(
        "inline-flex items-center rounded border px-1.5 py-0.5 text-[10px] font-semibold uppercase tracking-wider font-mono",
        severityBg(severity),
        className,
      )}
    >
      {severity} {severityLabel(severity)}
    </span>
  );
}

interface StatusBadgeProps {
  status: string;
  className?: string;
}

const STATUS_STYLES: Record<string, string> = {
  new:           "bg-cyan-DEFAULT/10 text-cyan-DEFAULT border-cyan-DEFAULT/30",
  acknowledged:  "bg-amber-500/10 text-amber-400 border-amber-500/30",
  investigating: "bg-purple-500/10 text-purple-400 border-purple-500/30",
  closed:        "bg-muted text-muted-foreground border-border",
  false_positive:"bg-muted text-muted-foreground border-border",
};

export function StatusBadge({ status, className }: StatusBadgeProps) {
  return (
    <span
      className={cn(
        "inline-flex items-center rounded border px-1.5 py-0.5 text-[10px] font-medium uppercase tracking-wider",
        STATUS_STYLES[status] ?? "bg-muted text-muted-foreground border-border",
        className,
      )}
    >
      {status.replace("_", " ")}
    </span>
  );
}
