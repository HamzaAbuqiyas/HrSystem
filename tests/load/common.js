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
  const r = http.post(`${BASE}/api/attendance/check-in`, JSON.stringify({ employeeId: user.employeeId }), { ...json(token), tags: { name: 'check-in' } });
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
    get('my attendance today', `/api/attendance/employees/${user.employeeId}/today`),
    get('news', '/api/engagement/announcements?take=3'),
    get('surveys', '/api/engagement/surveys'),
    get('notifications', '/api/audit/notifications'),
    get('ALL employees (celebrations)', '/api/employees'),   // suspected bottleneck: 5,000 rows for every visitor
  ];
  if (user.role === 'Manager') calls.push(get('who is in today', '/api/attendance/today'));
  const responses = http.batch(calls);
  responses.forEach((r) => check(r, { 'dashboard call OK': (x) => x.status === 200 }));
}
