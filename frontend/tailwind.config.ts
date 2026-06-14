import type { Config } from "tailwindcss";

const config: Config = {
  darkMode: ["class"],
  content: [
    "./src/pages/**/*.{js,ts,jsx,tsx,mdx}",
    "./src/components/**/*.{js,ts,jsx,tsx,mdx}",
    "./src/app/**/*.{js,ts,jsx,tsx,mdx}",
  ],
  theme: {
    extend: {
      colors: {
        background: "hsl(var(--background))",
        foreground: "hsl(var(--foreground))",
        surface:    "hsl(var(--surface))",
        border:     "hsl(var(--border))",
        muted:      { DEFAULT: "hsl(var(--muted))", foreground: "hsl(var(--muted-foreground))" },
        primary:    { DEFAULT: "hsl(var(--primary))", foreground: "hsl(var(--primary-foreground))" },
        accent:     { DEFAULT: "hsl(var(--accent))",  foreground: "hsl(var(--accent-foreground))" },
        destructive:{ DEFAULT: "hsl(var(--destructive))", foreground: "hsl(var(--destructive-foreground))" },
        // Severity palette
        severity: {
          critical: "#FF3B3B",
          high:     "#FF6B00",
          medium:   "#FFAB00",
          low:      "#00C853",
          info:     "#00D4FF",
        },
        // Brand cyan. The flat "cyan-DEFAULT" alias makes the `*-cyan-DEFAULT` utility classes
        // used across the app valid (Tailwind v3 does not emit a `-DEFAULT` suffix for the nested
        // DEFAULT key), restoring the brand accent everywhere.
        cyan: {
          DEFAULT: "#00D4FF",
          dim:     "#0099BB",
        },
        "cyan-DEFAULT": "#00D4FF",
      },
      fontFamily: {
        sans: ["var(--font-inter)", "system-ui", "sans-serif"],
        mono: ["var(--font-mono)", "JetBrains Mono", "Fira Code", "monospace"],
      },
      borderRadius: {
        lg: "var(--radius)",
        md: "calc(var(--radius) - 2px)",
        sm: "calc(var(--radius) - 4px)",
      },
      keyframes: {
        "pulse-glow": {
          "0%, 100%": { boxShadow: "0 0 4px 0 rgba(0,212,255,0.4)" },
          "50%":       { boxShadow: "0 0 12px 2px rgba(0,212,255,0.8)" },
        },
        "fade-in": {
          from: { opacity: "0", transform: "translateY(4px)" },
          to:   { opacity: "1", transform: "translateY(0)" },
        },
      },
      animation: {
        "pulse-glow": "pulse-glow 2s ease-in-out infinite",
        "fade-in":    "fade-in 0.2s ease-out",
      },
    },
  },
  plugins: [],
};

export default config;
