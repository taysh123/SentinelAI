"use client";

import { useIncidentHub } from "@/hooks/useIncidentHub";

export function IncidentHubProvider({ children }: { children: React.ReactNode }) {
  useIncidentHub();
  return <>{children}</>;
}
