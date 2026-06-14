"use client";

import { cn } from "@/lib/utils";
import { useSettingsStore } from "@/lib/stores/settingsStore";
import { useAuthStore } from "@/lib/stores/authStore";
import { Brain, Lock } from "lucide-react";

export function AiModeToggle() {
  const aiModeEnabled = useSettingsStore((s) => s.aiModeEnabled);
  const isLoading     = useSettingsStore((s) => s.isLoading);
  const setAiMode     = useSettingsStore((s) => s.setAiMode);
  const user          = useAuthStore((s) => s.user);

  const isAdmin    = user?.role === "admin";
  const canToggle  = isAdmin && !isLoading;

  async function handleToggle() {
    if (!canToggle) return;
    await setAiMode(!aiModeEnabled);
  }

  return (
    <div className="rounded-xl border border-border bg-surface p-6 space-y-4">
      <div className="flex items-start justify-between gap-4">
        <div className="space-y-1 flex-1">
          <div className="flex items-center gap-2">
            <Brain className="h-5 w-5 text-cyan-DEFAULT" />
            <h3 className="text-sm font-semibold text-foreground">AI-Powered Analysis</h3>
            <span className="inline-flex items-center rounded border border-cyan-DEFAULT/40 bg-cyan-DEFAULT/10
                             px-1.5 py-0.5 text-[10px] font-semibold uppercase tracking-wider text-cyan-DEFAULT">
              Paid Feature
            </span>
          </div>
          <p className="text-sm text-muted-foreground">
            Enable Claude-powered alert explanations, remediation suggestions, and analyst
            enrichment. When off, the platform runs fully without AI calls or cost.
          </p>
          {!isAdmin && (
            <p className="flex items-center gap-1.5 text-xs text-muted-foreground pt-1">
              <Lock className="h-3 w-3" />
              Contact your administrator to enable AI mode.
            </p>
          )}
        </div>

        {/* Toggle switch */}
        <button
          type="button"
          role="switch"
          aria-checked={aiModeEnabled}
          disabled={!canToggle}
          onClick={handleToggle}
          className={cn(
            "relative inline-flex h-6 w-11 shrink-0 cursor-pointer rounded-full border-2 border-transparent",
            "transition-colors duration-200 ease-in-out focus:outline-none focus-visible:ring-2",
            "focus-visible:ring-cyan-DEFAULT focus-visible:ring-offset-2 focus-visible:ring-offset-background",
            aiModeEnabled ? "bg-cyan-DEFAULT" : "bg-muted",
            !canToggle && "cursor-not-allowed opacity-50",
          )}
        >
          <span
            className={cn(
              "pointer-events-none inline-block h-5 w-5 rounded-full bg-white shadow-sm",
              "transform transition-transform duration-200 ease-in-out",
              aiModeEnabled ? "translate-x-5" : "translate-x-0",
            )}
          />
        </button>
      </div>

      <div className="flex items-center gap-2 rounded-md border border-border bg-background px-3 py-2">
        <span
          className={cn(
            "h-2 w-2 rounded-full",
            aiModeEnabled ? "bg-green-500 animate-pulse" : "bg-muted-foreground",
          )}
        />
        <span className="text-xs text-muted-foreground">
          {isLoading
            ? "Saving…"
            : aiModeEnabled
              ? "AI mode is ON — alert explanations active"
              : "AI mode is OFF — free mode, no AI cost"}
        </span>
      </div>
    </div>
  );
}
