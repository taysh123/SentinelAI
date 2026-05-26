import type { Metadata } from "next";
import { Shield } from "lucide-react";

export const metadata: Metadata = { title: "Sign In" };

export default function LoginPage() {
  return (
    <div className="space-y-6">
      <div className="flex flex-col items-center gap-2 text-center">
        <Shield className="w-10 h-10 text-cyan-DEFAULT" />
        <h1 className="text-2xl font-bold tracking-tight">SentinelAI</h1>
        <p className="text-sm text-muted-foreground">Sign in to your SOC dashboard</p>
      </div>

      <form className="space-y-4" action="#" method="post">
        <div className="space-y-1">
          <label htmlFor="email" className="text-sm font-medium text-foreground">
            Email
          </label>
          <input
            id="email"
            type="email"
            name="email"
            required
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
            placeholder="••••••••"
            className="w-full rounded-md border border-border bg-background px-3 py-2 text-sm placeholder:text-muted-foreground focus:outline-none focus:ring-1 focus:ring-cyan-DEFAULT"
          />
        </div>

        <button
          type="submit"
          className="w-full rounded-md bg-cyan-DEFAULT px-4 py-2 text-sm font-semibold text-background transition-opacity hover:opacity-90 focus:outline-none focus:ring-2 focus:ring-cyan-DEFAULT focus:ring-offset-2 focus:ring-offset-surface"
        >
          Sign In
        </button>
      </form>
    </div>
  );
}
