export default function AuthLayout({ children }: { children: React.ReactNode }) {
  return (
    <div className="min-h-screen flex items-center justify-center bg-background">
      <div className="relative w-full max-w-md">
        {/* Ambient glow */}
        <div className="absolute -inset-px rounded-2xl bg-gradient-to-br from-cyan/20 to-transparent blur-xl pointer-events-none" />
        <div className="relative rounded-2xl border border-border bg-surface p-8 shadow-2xl">
          {children}
        </div>
      </div>
    </div>
  );
}
