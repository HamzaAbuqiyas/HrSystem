// What one real person's browser does, as HTTP calls. Shared by the scenarios.
import http from 'k6/http';
import { check } from 'k6';
import { SharedArray } from 'k6/data';

export const BASE = __ENV.BASE || 'http://host.docker.internal:8000';
export const PASSWORD = 'Load#Test2026';
// The 5,000 people made by seed-company.mjs (loaded ONCE, shared by all virtual users).
export const users = new SharedArray('users', () => JSON.parse(open('./users.json')));

const json = (token) => ({ headers: { 'Content-Type': 'application/json', ...(token && { Authorization: `Bearer ${token}` }) } });

export function login(user) {
  const r = http.post(`${BASE}/api/auth/login`, JSON.stringify({ email: user.email, password: PASSWORD }), { ...json(), tags: { name: 'login' } });
  check(r, { 'login 200': (x) => x.status === 200 });
  return r.status === 200 ? r.json('accessToken') : null;
}

export function checkIn(user, token) {
  const r = http.post(`${BASE}/api/attendance/check-in`, JSON.stringify({ employeeId: user.employeeId }), { ...json(token), tags: { name: 'check-in' }, responseCallback: http.expectedStatuses(201, 409) });
  check(r, { 'check-in 201/409': (x) => x.status === 201 || x.status === 409 }); // 409 = already checked in today
}

// The dashboard: the browser fires these IN PARALLEL (http.batch), exactly like the Angular page does.
export function openDashboard(user, token) {
  const year = new Date().getFullYear();
  const get = (name, path) => ['GET', `${BASE}${path}`, null, { ...json(token), tags: { name } }];
  const calls = [
    get('my leaves', `/api/leaves?employeeId=${user.employeeId}`),
    get('leave balance', `/api/leaves/balance?employeeId=${user.employeeId}&year=${year}`),
    get('my profile', `/api/employees/${user.employeeId}`),
    // 404 = 'not checked in yet': a normal answer here, not an error.
    ['GET', `${BASE}/api/attendance/employees/${user.employeeId}/today`, null, { ...json(token), tags: { name: 'my attendance today' }, responseCallback: http.expectedStatuses(200, 404) }],
    get('news', '/api/engagement/announcements?take=3'),
    get('surveys', '/api/engagement/surveys'),
    get('notifications', '/api/audit/notifications'),
    get('celebrations', '/api/employees/celebrations'),       // was: ALL 5,000 employees for every visitor (fixed)
  ];
  if (user.role === 'Manager') calls.push(get('who is in today (count)', '/api/attendance/today/count'), get('head count', '/api/employees/page?page=1&pageSize=1'));
  const responses = http.batch(calls);
  responses.forEach((r) => check(r, { 'dashboard call OK': (x) => x.status === 200 || (x.status === 404 && x.url.endsWith('/today')) }));
}

// Saves the numbers to results/<NAME>.json (and prints a short table), so a result survives even if the window is lost.
export function summary(name) {
  return (data) => {
    const m = data.metrics, ms = (v) => (v == null ? '-' : v >= 1000 ? (v / 1000).toFixed(2) + ' s' : v.toFixed(0) + ' ms');
    const lines = [`=== ${name} ===`];
    for (const [key, metric] of Object.entries(m)) {
      if (key.startsWith('http_req_duration{name:')) lines.push(`${key.slice(23, -1).padEnd(32)} p95 ${ms(metric.values['p(95)']).padStart(8)}   avg ${ms(metric.values.avg)}`);
    }
    lines.push(`requests ${m.http_reqs.values.count}, failed ${(m.http_req_failed.values.rate * 100).toFixed(2)}%, visitors ${m.iterations.values.count}, dropped ${m.dropped_iterations?.values.count ?? 0}`);
    lines.push(`overall p95 ${ms(m.http_req_duration.values['p(95)'])}, received ${(m.data_received.values.count / 1e6).toFixed(0)} MB`);
    for (const [key, metric] of Object.entries(m)) {
      for (const [rule, t] of Object.entries(metric.thresholds ?? {})) lines.push(`${t.ok ? 'PASS' : 'FAIL'}  ${key} ${rule}`);
    }
    return { [`/scripts/results/${name}.json`]: JSON.stringify(data, null, 1), stdout: lines.join('\n') + '\n' };
  };
}
