"use client";

import { cn } from "@/lib/utils";
import type { ConnectionStatus } from "@/lib/stores/alertStore";

interface ConnectionStatusProps {
  status: ConnectionStatus;
  className?: string;
}

const LABEL: Record<ConnectionStatus, string> = {
  connected:    "Live",
  connecting:   "Connecting",
  reconnecting: "Reconnecting",
  disconnected: "Offline",
};

const DOT: Record<ConnectionStatus, string> = {
  connected:    "bg-green-500 animate-pulse",
  connecting:   "bg-amber-400 animate-pulse",
  reconnecting: "bg-amber-400 animate-pulse",
  disconnected: "bg-severity-critical",
};

export function ConnectionStatusIndicator({ status, className }: ConnectionStatusProps) {
  return (
    <span className={cn("flex items-center gap-1.5 text-xs text-muted-foreground", className)}>
      <span className={cn("h-1.5 w-1.5 rounded-full", DOT[status])} />
      {LABEL[status]}
    </span>
  );
}
