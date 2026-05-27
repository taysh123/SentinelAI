"use client";

import { useEffect } from "react";
import { setTokenGetter } from "@/lib/api/client";
import { useAuthStore } from "@/lib/stores/authStore";

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const getAccessToken = useAuthStore((s) => s.getAccessToken);

  useEffect(() => {
    setTokenGetter(getAccessToken);
  }, [getAccessToken]);

  return <>{children}</>;
}
