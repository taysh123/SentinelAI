export type SeverityLevel = "critical" | "high" | "medium" | "low";

export function severityLevel(severity: number): SeverityLevel {
  if (severity >= 90) return "critical";
  if (severity >= 70) return "high";
  if (severity >= 40) return "medium";
  return "low";
}

export function severityLabel(severity: number): string {
  return severityLevel(severity).charAt(0).toUpperCase() +
    severityLevel(severity).slice(1);
}

export function severityColor(severity: number): string {
  const level = severityLevel(severity);
  return {
    critical: "text-severity-critical",
    high:     "text-severity-high",
    medium:   "text-severity-medium",
    low:      "text-severity-low",
  }[level];
}

export function severityBg(severity: number): string {
  const level = severityLevel(severity);
  return {
    critical: "bg-severity-critical/10 text-severity-critical border-severity-critical/30",
    high:     "bg-severity-high/10 text-severity-high border-severity-high/30",
    medium:   "bg-severity-medium/10 text-severity-medium border-severity-medium/30",
    low:      "bg-severity-low/10 text-severity-low border-severity-low/30",
  }[level];
}
