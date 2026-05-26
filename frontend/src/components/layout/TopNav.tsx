"use client";

import { Bell, Search, User } from "lucide-react";

export function TopNav() {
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
        {/* Alert bell */}
        <button
          type="button"
          className="relative p-2 rounded-md text-muted-foreground hover:text-foreground hover:bg-border/60 transition-colors"
          aria-label="Notifications"
        >
          <Bell className="w-4 h-4" />
          {/* Unread indicator — connected in Phase 4 */}
          <span className="absolute top-1.5 right-1.5 h-1.5 w-1.5 rounded-full bg-severity-critical" />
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
        </button>
      </div>
    </header>
  );
}
