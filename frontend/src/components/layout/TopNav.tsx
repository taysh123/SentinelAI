"use client";

import { Bell, Brain, Search, User } from "lucide-react";
import { useAlertStore } from "@/lib/stores/alertStore";
import { useAuthStore } from "@/lib/stores/authStore";
import { useSettingsStore } from "@/lib/stores/settingsStore";
import { severityLevel } from "@/lib/severity";
import { cn } from "@/lib/utils";

export function TopNav() {
  const liveAlerts    = useAlertStore((s) => s.liveAlerts);
  const user          = useAuthStore((s) => s.user);
  const aiModeEnabled = useSettingsStore((s) => s.aiModeEnabled);

  const unreadCritical = liveAlerts.filter(
    (a) => a.status === "new" && severityLevel(a.severity) === "critical",
  ).length;

  return (
    <header className="flex h-14 items-center justify-between border-b border-border bg-surface px-6 shrink-0">
      {/* Search */}
      <div className="flex items-center gap-2 w-72 rounded-md border border-border bg-background px-3 py-1.5">
        <Search className="w-3.5 h-3.5 text-muted-foreground shrink-0" />
        <input
          type="text"
          placeholder="Search events, alerts, agents..."
          className="flex-1 bg-transparent text-sm placeholder:text-muted-foreground focus:outline-none"
        />
        <kbd className="hidden lg:inline-flex items-center rounded border border-border px-1.5 text-[10px] text-muted-foreground font-mono">
          ⌘K
        </kbd>
      </div>

      {/* Right actions */}
      <div className="flex items-center gap-3">
        {/* AI mode indicator */}
        {aiModeEnabled && (
          <span
            title="AI mode is active"
            className="hidden sm:flex items-center gap-1 rounded-md border border-cyan-DEFAULT/40
                       bg-cyan-DEFAULT/10 px-2 py-1 text-[10px] font-semibold uppercase tracking-wider
                       text-cyan-DEFAULT"
          >
            <Brain className="h-3 w-3 animate-pulse" />
            AI
          </span>
        )}
        {/* Alert bell */}
        <button
          type="button"
          className="relative p-2 rounded-md text-muted-foreground hover:text-foreground hover:bg-border/60 transition-colors"
          aria-label="Notifications"
        >
          <Bell className="w-4 h-4" />
          {unreadCritical > 0 && (
            <span
              className={cn(
                "absolute -top-0.5 -right-0.5 flex h-4 w-4 items-center justify-center rounded-full",
                "bg-severity-critical text-[9px] font-bold text-white",
              )}
            >
              {unreadCritical > 9 ? "9+" : unreadCritical}
            </span>
          )}
        </button>

        {/* Avatar */}
        <button
          type="button"
          className="flex items-center gap-2 rounded-lg p-1.5 hover:bg-border/60 transition-colors"
          aria-label="User menu"
        >
          <span className="flex h-7 w-7 items-center justify-center rounded-full bg-cyan-DEFAULT/20 text-cyan-DEFAULT">
            <User className="w-4 h-4" />
          </span>
          {user && (
            <span className="hidden lg:block text-xs text-muted-foreground max-w-24 truncate">
              {user.fullName || user.email}
            </span>
          )}
        </button>
      </div>
    </header>
  );
}
