"use client";

import { useEffect } from "react";
import { useRouter } from "next/navigation";
import { useAuthStore } from "@/lib/stores/authStore";

export function AuthGuard({ children }: { children: React.ReactNode }) {
  const accessToken = useAuthStore((s) => s.accessToken);
  const hasHydrated = useAuthStore((s) => s._hasHydrated);
  const router = useRouter();

  useEffect(() => {
    // Do not redirect until the persist middleware has finished reading localStorage.
    // Without this guard, the store starts with accessToken: null (in-memory default)
    // and the redirect fires before the real token is restored — causing a spurious
    // logout on every page refresh even when the user is authenticated.
    if (!hasHydrated) return;
    if (!accessToken) {
      router.replace("/login");
    }
  }, [hasHydrated, accessToken, router]);

  // Render nothing while localStorage is being read (typically <5ms, imperceptible).
  if (!hasHydrated) return null;
  // After hydration: user is genuinely unauthenticated — redirect is in-flight.
  if (!accessToken) return null;

  return <>{children}</>;
}
