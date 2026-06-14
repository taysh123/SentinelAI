"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { Shield, Sparkles } from "lucide-react";
import { authApi } from "@/lib/api/auth";
import { useAuthStore } from "@/lib/stores/authStore";
import { GoogleSignInButton } from "@/components/auth/GoogleSignInButton";

// Demo credentials are configurable but default to the seeded demo analyst account.
// These are intentionally public — this is a portfolio demo, not a production deployment.
const DEMO_EMAIL =
  process.env.NEXT_PUBLIC_DEMO_EMAIL ?? "admin@sentinelai.local";
const DEMO_PASSWORD =
  process.env.NEXT_PUBLIC_DEMO_PASSWORD ?? "SentinelAdmin123!";

// Google sign-in is optional: shown only when the deployer configures a Client ID.
const GOOGLE_CLIENT_ID = process.env.NEXT_PUBLIC_GOOGLE_CLIENT_ID;

export default function LoginPage() {
  const router = useRouter();
  const setAuth = useAuthStore((s) => s.setAuth);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);
  const [demoLoading, setDemoLoading] = useState(false);

  const busy = loading || demoLoading;

  // Single sign-in path reused by both the form and the demo button.
  async function signIn(email: string, password: string) {
    setError(null);
    const res = await authApi.login({ email, password });
    setAuth(res.user, res.accessToken, res.refreshToken);
    router.replace("/dashboard");
  }

  async function handleSubmit(e: React.FormEvent<HTMLFormElement>) {
    e.preventDefault();
    setLoading(true);
    const form = new FormData(e.currentTarget);
    try {
      await signIn(form.get("email") as string, form.get("password") as string);
    } catch {
      setError("Invalid email or password");
    } finally {
      setLoading(false);
    }
  }

  async function handleDemo() {
    setDemoLoading(true);
    try {
      await signIn(DEMO_EMAIL, DEMO_PASSWORD);
    } catch {
      setError("Demo sign-in failed — is the backend running?");
    } finally {
      setDemoLoading(false);
    }
  }

  async function handleGoogle(credential: string) {
    setError(null);
    setLoading(true);
    try {
      const res = await authApi.google(credential);
      setAuth(res.user, res.accessToken, res.refreshToken);
      router.replace("/dashboard");
    } catch {
      setError("Google sign-in failed. Please try again.");
    } finally {
      setLoading(false);
    }
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-col items-center gap-2 text-center">
        <Shield className="h-10 w-10 text-cyan-DEFAULT" />
        <h1 className="text-2xl font-bold tracking-tight">SentinelAI</h1>
        <p className="text-sm text-muted-foreground">Sign in to your SOC dashboard</p>
      </div>

      <form className="space-y-4" onSubmit={handleSubmit}>
        {error && (
          <p
            role="alert"
            className="rounded-md border border-severity-critical/30 bg-severity-critical/10 px-3 py-2 text-sm text-severity-critical"
          >
            {error}
          </p>
        )}

        <div className="space-y-1">
          <label htmlFor="email" className="text-sm font-medium text-foreground">
            Email
          </label>
          <input
            id="email"
            type="email"
            name="email"
            required
            autoComplete="username"
            placeholder="analyst@company.com"
            className="w-full rounded-md border border-border bg-background px-3 py-2 text-sm placeholder:text-muted-foreground focus:outline-none focus:ring-1 focus:ring-cyan-DEFAULT"
          />
        </div>

        <div className="space-y-1">
          <label htmlFor="password" className="text-sm font-medium text-foreground">
            Password
          </label>
          <input
            id="password"
            type="password"
            name="password"
            required
            autoComplete="current-password"
            placeholder="••••••••"
            className="w-full rounded-md border border-border bg-background px-3 py-2 text-sm placeholder:text-muted-foreground focus:outline-none focus:ring-1 focus:ring-cyan-DEFAULT"
          />
        </div>

        <button
          type="submit"
          disabled={busy}
          className="w-full rounded-md bg-cyan-DEFAULT px-4 py-2 text-sm font-semibold text-background transition-opacity hover:opacity-90 disabled:opacity-50 focus:outline-none focus:ring-2 focus:ring-cyan-DEFAULT focus:ring-offset-2 focus:ring-offset-surface"
        >
          {loading ? "Signing in…" : "Sign In"}
        </button>
      </form>

      {/* Divider */}
      <div className="flex items-center gap-3" aria-hidden>
        <span className="h-px flex-1 bg-border" />
        <span className="text-[11px] uppercase tracking-widest text-muted-foreground">
          or
        </span>
        <span className="h-px flex-1 bg-border" />
      </div>

      {/* One-click demo — same auth flow, seeded analyst account */}
      <button
        type="button"
        onClick={handleDemo}
        disabled={busy}
        className="flex w-full items-center justify-center gap-2 rounded-md border border-cyan-DEFAULT/40 bg-cyan-DEFAULT/5 px-4 py-2 text-sm font-semibold text-cyan-DEFAULT transition-colors hover:bg-cyan-DEFAULT/10 disabled:opacity-50 focus:outline-none focus:ring-2 focus:ring-cyan-DEFAULT focus:ring-offset-2 focus:ring-offset-surface"
      >
        <Sparkles className="h-4 w-4" aria-hidden />
        {demoLoading ? "Loading demo…" : "Sign in as demo analyst"}
      </button>

      {/* Continue with Google — only shown when configured; first sign-in auto-creates a user */}
      {GOOGLE_CLIENT_ID && (
        <div className="flex justify-center">
          <GoogleSignInButton
            clientId={GOOGLE_CLIENT_ID}
            onCredential={handleGoogle}
            disabled={busy}
          />
        </div>
      )}

      {/* Demo credentials hint for manual sign-in */}
      <div className="rounded-md border border-border bg-surface/50 px-3 py-2.5 text-center text-xs text-muted-foreground">
        <span className="font-medium text-foreground">Demo credentials</span>
        <br />
        <span className="font-mono">{DEMO_EMAIL}</span>
        {" · "}
        <span className="font-mono">{DEMO_PASSWORD}</span>
      </div>
    </div>
  );
}
