// SMOKE TEST: does the whole system work end to end, through a real browser?
// Not a detailed test (the .NET tests do that): it catches "the page is blank", "a service is down", "a CSP blocks the app".
//   BASE_URL (default http://localhost:4200), ADMIN_EMAIL, ADMIN_PASSWORD, SCREENSHOTS (folder), BROWSER_PATH (optional: a local Edge/Chrome)
import { chromium } from 'playwright';
import { mkdirSync } from 'node:fs';

const base = process.env.BASE_URL ?? 'http://localhost:4200';
const out = process.env.SCREENSHOTS ?? 'screenshots';
mkdirSync(out, { recursive: true });

const browser = await chromium.launch(process.env.BROWSER_PATH ? { executablePath: process.env.BROWSER_PATH } : {});
const page = await (await browser.newContext({ viewport: { width: 1400, height: 900 }, ignoreHTTPSErrors: true })).newPage();
const problems = [];
page.on('pageerror', e => problems.push(`${page.url()} JS error: ${e.message}`));
page.on('console', m => { if (m.type() === 'error') problems.push(`${page.url()} console: ${m.text().slice(0, 200)}`); });
page.on('response', r => { if (r.url().includes('/api/') && r.status() >= 400) problems.push(`${page.url()} -> ${r.status()} ${new URL(r.url()).pathname}`); });

async function visit(path, mustSee) {
  await page.goto(base + path);
  await page.waitForLoadState('networkidle');
  const ok = await page.getByText(mustSee, { exact: false }).first().isVisible().catch(() => false);
  if (!ok) problems.push(`${path}: expected to see "${mustSee}"`);
  await page.screenshot({ path: `${out}/${path.replace(/\W+/g, '_') || 'home'}.png`, fullPage: true });
  console.log(`${ok ? 'ok  ' : 'FAIL'} ${path}`);
}

// 1. Public pages (no login).
await visit('/login', 'Forgot password?');
await visit('/careers', 'Join our team');
await visit('/forgot-password', 'Forgot your password?');

// 2. Log in as the seeded admin (the account Identity creates on startup).
await page.goto(base + '/login');
await page.fill('input[name=email]', process.env.ADMIN_EMAIL ?? 'admin@hrsystem.local');
await page.fill('input[name=password]', process.env.ADMIN_PASSWORD ?? '');
await page.click('button[type=submit]');
await page.waitForURL(base + '/', { timeout: 15000 }).catch(() => problems.push('login: did not reach the dashboard'));

// 3. Every main page: it must render its title and make no failing API call.
const pages = [
  ['/', 'Dashboard'], ['/employees', 'Employees'], ['/org-chart', 'Org chart'], ['/onboarding', 'Onboarding'],
  ['/recruitment', 'Recruitment'], ['/goals', 'Goals'], ['/reviews', 'Performance'], ['/training', 'Training'],
  ['/leaves', 'leave'], ['/calendar', 'calendar'], ['/approvals', 'Approvals'], ['/payslips', 'payslips'],
  ['/expenses', 'Expenses'], ['/payroll', 'Payroll'], ['/news', 'Announcements'], ['/surveys', 'surveys'],
  ['/assets', 'Assets'], ['/audit', 'Audit log'], ['/reports', 'Reports'], ['/settings', 'Settings'],
];
for (const [path, title] of pages) await visit(path, title);

await browser.close();
if (problems.length) {
  console.error(`\n${problems.length} problem(s):\n- ${problems.join('\n- ')}`);
  process.exit(1);
}
console.log(`\nSmoke test passed: ${pages.length + 3} pages, no errors.`);
