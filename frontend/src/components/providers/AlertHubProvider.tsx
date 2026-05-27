"use client";

import { useAlertHub } from "@/hooks/useAlertHub";

export function AlertHubProvider({ children }: { children: React.ReactNode }) {
  useAlertHub();
  return <>{children}</>;
}
