// Waits until every service answers its health check (through the gateway: /health/<service>).
// CI starts the stack and runs this before the smoke test. Gives up after 5 minutes.
const gateway = process.env.GATEWAY_URL ?? 'http://localhost:8000';
const services = ['identity', 'employees', 'leave', 'attendance', 'payroll', 'recruitment', 'expenses', 'assets', 'audit', 'onboarding', 'development', 'engagement'];
const deadline = Date.now() + 5 * 60_000;

let pending = [...services];
while (pending.length && Date.now() < deadline) {
  const results = await Promise.all(pending.map(async s => {
    try { return (await fetch(`${gateway}/health/${s}`)).ok ? null : s; } catch { return s; }
  }));
  pending = results.filter(Boolean);
  if (pending.length) { console.log(`waiting for: ${pending.join(', ')}`); await new Promise(r => setTimeout(r, 5000)); }
}
if (pending.length) { console.error(`Not healthy after 5 minutes: ${pending.join(', ')}`); process.exit(1); }
console.log('All services healthy.');
