// STRESS: logged-in people using the app all day, and MORE of them every minute, until it breaks.
// "ramping-vus" = N people clicking around in a loop with thinking time. We watch where p95 and errors go bad.
import exec from 'k6/execution';
import http from 'k6/http';
import { sleep, check } from 'k6';
import { BASE, users, login, openDashboard } from './common.js';

export const options = {
  scenarios: {
    office: {
      executor: 'ramping-vus', startVUs: 10,
      stages: [
        { target: 100, duration: '1m' },   // a normal busy morning: 100 people at the same second
        { target: 100, duration: '1m' },
        { target: 300, duration: '1m' },   // 3x
        { target: 300, duration: '1m' },
        { target: 600, duration: '1m' },   // 6x: where does it break?
        { target: 600, duration: '1m' },
        { target: 0, duration: '30s' },
      ],
    },
  },
  thresholds: { http_req_failed: ['rate<0.01'], http_req_duration: ['p(95)<1000'] },
};

let me, token; // per virtual user: log in ONCE (like a real session), then keep clicking

export default function () {
  if (!token) { me = users[(exec.vu.idInTest * 7) % users.length]; token = login(me); if (!token) return; }
  const auth = { headers: { Authorization: `Bearer ${token}` } };

  openDashboard(me, token);
  sleep(2 + Math.random() * 3);              // reading
  const page = Math.random();
  const r = page < 0.4 ? http.get(`${BASE}/api/leaves?employeeId=${me.employeeId}`, { ...auth, tags: { name: 'leaves page' } })
          : page < 0.7 ? http.get(`${BASE}/api/payroll/payslips/me`, { ...auth, tags: { name: 'payslips page' } })
          : http.get(`${BASE}/api/employees/org-chart`, { ...auth, tags: { name: 'org chart (5,000 people)' } });
  check(r, { 'page OK': (x) => x.status === 200 });
  sleep(2 + Math.random() * 3);
}
