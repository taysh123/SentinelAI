import { Sidebar }            from "@/components/layout/Sidebar";
import { TopNav }              from "@/components/layout/TopNav";
import { AlertHubProvider }    from "@/components/providers/AlertHubProvider";
import { IncidentHubProvider } from "@/components/providers/IncidentHubProvider";
import { AuthGuard }           from "@/components/providers/AuthGuard";
import { SettingsProvider }    from "@/components/providers/SettingsProvider";

export default function DashboardLayout({ children }: { children: React.ReactNode }) {
  return (
    <AuthGuard>
      <SettingsProvider>
        <AlertHubProvider>
          <IncidentHubProvider>
          <div className="flex h-screen overflow-hidden bg-background">
            <Sidebar />
            <div className="flex flex-1 flex-col overflow-hidden">
              <TopNav />
              <main className="flex-1 overflow-y-auto p-6">
                {children}
              </main>
            </div>
          </div>
          </IncidentHubProvider>
        </AlertHubProvider>
      </SettingsProvider>
    </AuthGuard>
  );
}
