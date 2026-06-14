// SentinelAI portfolio screenshot capture.
// Drives the *installed* Chrome (no browser download). Requires the dev stack running:
//   API  http://localhost:5004   Frontend  http://localhost:3000
// Usage: node capture.mjs [investigatingIncidentId]
import { chromium } from "playwright";
import { fileURLToPath, pathToFileURL } from "node:url";
import { dirname, join, resolve } from "node:path";
import { mkdirSync } from "node:fs";

const __dirname = dirname(fileURLToPath(import.meta.url));
const APP = process.env.APP_URL ?? "http://localhost:3000";
const API = process.env.API_URL ?? "http://localhost:5004";
const OUT_ROOT = resolve(__dirname, "../../docs/portfolio/screenshots");
const ARCH = pathToFileURL(join(__dirname, "architecture.html")).href;

// Capture sets: each gets its own viewport / scale / full-page strategy.
const SETS = [
  { name: "github",     width: 1440, height: 900,  dsf: 2, fullPage: false },
  { name: "portfolio",  width: 1920, height: 1080, dsf: 2, fullPage: false },
  { name: "case-study", width: 1440, height: 1000, dsf: 2, fullPage: true  },
];

const DEMO = { email: "admin@sentinelai.local", password: "SentinelAdmin123!" };

async function getToken(request) {
  const res = await request.post(`${API}/api/v1/auth/login`, { data: DEMO });
  return (await res.json()).accessToken;
}
async function findInvestigatingIncident(request, token) {
  const res = await request.get(`${API}/api/v1/incidents?status=investigating&pageSize=1`, {
    headers: { Authorization: `Bearer ${token}` },
  });
  const body = await res.json();
  return body.items?.[0]?.id ?? null;
}

async function shoot(page, set, name, opts = {}) {
  const path = join(OUT_ROOT, set.name, `${name}.png`);
  if (opts.locator) {
    try { await opts.locator.screenshot({ path }); console.log(`  [${set.name}] ${name} (element)`); return; }
    catch { /* fall through to page */ }
  }
  await page.screenshot({ path, fullPage: set.fullPage, animations: "disabled" });
  console.log(`  [${set.name}] ${name}`);
}

async function run() {
  const cliIncident = process.argv[2] || null;
  for (const set of SETS) mkdirSync(join(OUT_ROOT, set.name), { recursive: true });

  const browser = await chromium.launch({ channel: "chrome", headless: true });

  for (const set of SETS) {
    console.log(`\n=== set: ${set.name} (${set.width}x${set.height}) ===`);
    const context = await browser.newContext({
      viewport: { width: set.width, height: set.height },
      deviceScaleFactor: set.dsf,
      locale: "en-US",
    });
    // Hide the Next.js dev overlay / toast so it doesn't appear in shots.
    await context.addInitScript(() => {
      const css = "nextjs-portal,[data-nextjs-toast],[data-nextjs-dialog-overlay],#__next-build-watcher{display:none!important}";
      const apply = () => {
        const s = document.createElement("style");
        s.textContent = css;
        document.documentElement.appendChild(s);
      };
      if (document.documentElement) apply();
      else document.addEventListener("DOMContentLoaded", apply);
    });
    const page = await context.newPage();
    const token = await getToken(context.request);
    const incidentId = cliIncident || (await findInvestigatingIncident(context.request, token));

    // 1) Login page (all three sign-in options)
    await page.goto(`${APP}/login`, { waitUntil: "networkidle" });
    await page.getByRole("button", { name: /demo analyst/i }).waitFor({ timeout: 15000 });
    await page.waitForTimeout(1500); // let the Google button iframe render
    const authCard = page.locator("div.space-y-6").first();
    await shoot(page, set, "01-login");
    await shoot(page, set, "02-demo-analyst", { locator: authCard });
    await shoot(page, set, "03-google-login", { locator: authCard });

    // 2) Sign in via the demo button -> dashboard
    await page.getByRole("button", { name: /demo analyst/i }).click();
    await page.waitForURL("**/dashboard", { timeout: 20000 });
    await page.getByText(/SOC Overview/i).waitFor({ timeout: 15000 });
    await page.waitForTimeout(3500); // let SignalR connect + incident widgets populate
    await shoot(page, set, "04-dashboard");
    await shoot(page, set, "10-realtime-updates");

    // 3) Live alerts
    await page.goto(`${APP}/alerts`, { waitUntil: "networkidle" });
    await page.waitForTimeout(2500);
    await shoot(page, set, "05-live-alerts");
    // expand the first alert -> AI analysis panel (AI mode is on via seed)
    try {
      await page.locator("button").filter({ hasText: /·|ago/ }).first().click({ timeout: 5000 });
      await page.getByText(/AI Analysis/i).first().waitFor({ timeout: 8000 });
      await page.waitForTimeout(800);
    } catch { /* leave as-is if expansion selector misses */ }
    await shoot(page, set, "06-ai-analysis");

    // 4) Settings / AI mode
    await page.goto(`${APP}/settings`, { waitUntil: "networkidle" });
    await page.waitForTimeout(1500);
    await shoot(page, set, "07-settings-ai-mode");

    // 5) Incident Kanban board
    await page.goto(`${APP}/incidents`, { waitUntil: "networkidle" });
    await page.getByText(/Investigating/i).first().waitFor({ timeout: 12000 });
    await page.waitForTimeout(2000);
    await shoot(page, set, "08-incident-kanban");

    // 6) Incident detail
    if (incidentId) {
      await page.goto(`${APP}/incidents/${incidentId}`, { waitUntil: "networkidle" });
      await page.getByText(/Timeline/i).first().waitFor({ timeout: 12000 });
      await page.waitForTimeout(1500);
      await shoot(page, set, "09-incident-detail");
    } else {
      console.log("  (no investigating incident id — skipped 09-incident-detail)");
    }

    // 7) Architecture overview (offline HTML diagram)
    await page.goto(ARCH, { waitUntil: "networkidle" });
    await page.waitForTimeout(400);
    await shoot(page, set, "11-architecture-overview");

    await context.close();
  }

  await browser.close();
  console.log("\nDone. Screenshots in docs/portfolio/screenshots/{github,portfolio,case-study}/");
}

run().catch((err) => { console.error(err); process.exit(1); });
