"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import {
  Shield,
  Bell,
  FileWarning,
  Monitor,
  Search,
  BookOpen,
  Settings,
  Activity,
} from "lucide-react";
import { cn } from "@/lib/utils";

const navItems = [
  { href: "/dashboard",  icon: Activity,     label: "Overview" },
  { href: "/alerts",     icon: Bell,         label: "Alerts" },
  { href: "/incidents",  icon: FileWarning,  label: "Incidents" },
  { href: "/agents",     icon: Monitor,      label: "Agents" },
  { href: "/logs",       icon: Search,       label: "Log Explorer" },
  { href: "/rules",      icon: BookOpen,     label: "Detection Rules" },
  { href: "/settings",   icon: Settings,     label: "Settings" },
];

export function Sidebar() {
  const pathname = usePathname();

  return (
    <aside className="flex w-60 flex-col border-r border-border bg-surface shrink-0">
      {/* Logo */}
      <div className="flex items-center gap-2.5 px-5 py-4 border-b border-border">
        <Shield className="w-6 h-6 text-cyan-DEFAULT shrink-0" />
        <span className="font-bold text-sm tracking-wide">SentinelAI</span>
      </div>

      {/* Nav */}
      <nav className="flex-1 overflow-y-auto py-3 px-2 space-y-0.5">
        {navItems.map(({ href, icon: Icon, label }) => {
          const active = pathname === href || pathname.startsWith(href + "/");
          return (
            <Link
              key={href}
              href={href}
              className={cn(
                "flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-colors",
                active
                  ? "bg-cyan-DEFAULT/10 text-cyan-DEFAULT"
                  : "text-muted-foreground hover:bg-border/60 hover:text-foreground"
              )}
            >
              <Icon className="w-4 h-4 shrink-0" />
              {label}
              {active && (
                <span className="ml-auto h-1.5 w-1.5 rounded-full bg-cyan-DEFAULT" />
              )}
            </Link>
          );
        })}
      </nav>

      {/* Footer */}
      <div className="px-4 py-3 border-t border-border">
        <p className="text-[11px] text-muted-foreground font-mono">v0.1.0-alpha</p>
      </div>
    </aside>
  );
}
