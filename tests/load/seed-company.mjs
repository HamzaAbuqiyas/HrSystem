// Builds a 5,000-person company through the PUBLIC API (like HR would, just faster):
// 50 departments, 250 managers (5 per department), 4,750 employees, and a login for every one of them.
// Every hire is a real EmployeeCreated event -> Onboarding checklists, Audit entries, welcome emails (async pipeline test).
//   node seed-company.mjs  (GATEWAY_URL, ADMIN_PASSWORD, EMPLOYEES=5000)
import { writeFileSync } from 'node:fs';

const gateway = process.env.GATEWAY_URL ?? 'http://localhost:8000';
const total = Number(process.env.EMPLOYEES ?? 5000);
const PASSWORD = 'Load#Test2026';            // every simulated person (test stack only)
const CONCURRENCY = 16;

const post = async (path, body, token) => {
  const r = await fetch(gateway + path, { method: 'POST', headers: { 'Content-Type': 'application/json', ...(token && { Authorization: `Bearer ${token}` }) }, body: JSON.stringify(body) });
  const text = await r.text();
  if (!r.ok) throw new Error(`${path} -> ${r.status} ${text.slice(0, 200)}`);
  return text ? JSON.parse(text) : null;
};
// Runs fn over items, CONCURRENCY at a time, with a progress line.
async function inParallel(label, items, fn) {
  let done = 0, next = 0; const started = Date.now(); const results = new Array(items.length);
  await Promise.all(Array.from({ length: CONCURRENCY }, async () => {
    while (next < items.length) { const i = next++; results[i] = await fn(items[i], i); if (++done % 250 === 0 || done === items.length)
      console.log(`${label}: ${done}/${items.length}  (${(done / ((Date.now() - started) / 1000)).toFixed(0)}/s)`); }
  }));
  return results;
}

const admin = (await post('/api/auth/login', { email: 'admin@hrsystem.local', password: process.env.ADMIN_PASSWORD })).accessToken;
const t0 = Date.now();
const first = ['Omar', 'Lina', 'Sami', 'Rana', 'Yousef', 'Dana', 'Khaled', 'Maya', 'Tareq', 'Noor', 'Hadi', 'Salma', 'Zaid', 'Hiba', 'Fadi', 'Reem'];
const last = ['Haddad', 'Nasser', 'Khoury', 'Saleh', 'Mansour', 'Aziz', 'Barakat', 'Daher', 'Farah', 'Hamdan', 'Jaber', 'Karam'];

const departments = await inParallel('departments', Array.from({ length: 50 }, (_, i) => i),
  async i => (await post('/api/departments', { name: `Department ${String(i + 1).padStart(2, '0')}` }, admin)).id);

const person = (i, departmentId, managerId) => ({
  firstName: first[i % first.length], lastName: `${last[i % last.length]}${i}`, email: `emp${i}@load.test`,
  hireDate: '2025-01-01', departmentId, managerId, jobTitle: managerId ? 'Specialist' : 'Team Manager', monthlySalary: 1500 + (i % 40) * 50
});
const managerCount = Math.round(total / 20);
const managers = await inParallel('managers', Array.from({ length: managerCount }, (_, i) => i),
  async i => ({ i, id: (await post('/api/employees', person(i, departments[i % 50], null), admin)).id, dept: departments[i % 50] }));
const staff = await inParallel('employees', Array.from({ length: total - managerCount }, (_, k) => k + managerCount),
  async i => { const m = managers[i % managerCount]; return { i, id: (await post('/api/employees', person(i, m.dept, m.id), admin)).id, managerId: m.id }; });

// Logins (Identity hashes each password on purpose = slow by design: this step shows it).
const people = [...managers.map(m => ({ ...m, role: 'Manager' })), ...staff.map(s => ({ ...s, role: 'Employee' }))];
await inParallel('logins', people, async p => {
  const user = await post('/api/auth/register', { email: `emp${p.i}@load.test`, password: PASSWORD, employeeId: p.id }, admin);
  if (p.role === 'Manager') await post(`/api/auth/users/${user.id}/roles`, { role: 'Manager' }, admin);
});

writeFileSync('users.json', JSON.stringify(people.map(p => ({ email: `emp${p.i}@load.test`, employeeId: p.id, role: p.role, managerId: p.managerId ?? null }))));
console.log(`\nCompany ready: ${people.length} people in ${((Date.now() - t0) / 1000).toFixed(0)} s -> users.json (password ${PASSWORD})`);
