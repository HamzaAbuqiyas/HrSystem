// SPIKE: 9:00, everybody arrives. ~5,000 people log in, check in and open the dashboard within ~5 minutes.
// "arrival-rate" = NEW people per second, whatever the system's speed (real people don't wait for each other).
// If HrSystem slows down, k6 needs more virtual users; if it runs out of them, arrivals are DROPPED (= people who gave up).
import exec from 'k6/execution';
import { sleep } from 'k6';
import { users, login, checkIn, openDashboard, summary } from './common.js';

const PEAK = Number(__ENV.PEAK || 20);   // people arriving per second at the peak

export const options = {
  scenarios: {
    morning: {
      executor: 'ramping-arrival-rate', startRate: 1, timeUnit: '1s', preAllocatedVUs: 100, maxVUs: Number(__ENV.MAX_VUS || 1500),
      stages: [
        { target: PEAK, duration: __ENV.RAMP || '1m' },   // 8:55 -> 9:00
        { target: PEAK, duration: __ENV.HOLD || '3m30s' },// 9:00 -> 9:03 everyone arrives
        { target: 0, duration: '30s' },                   // the last ones
      ],
    },
  },
  // The "contract": what counts as GOOD for a user. Broken thresholds = k6 says the test FAILED.
  thresholds: {
    http_req_failed: ['rate<0.01'],                          // less than 1% errors
    'http_req_duration{name:login}': ['p(95)<2000'],          // 95% of logins under 2 s
    'http_req_duration{name:check-in}': ['p(95)<1000'],
    'http_req_duration{name:celebrations}': ['p(95)<1000'],
  },
};

export default function () {
  const user = users[exec.scenario.iterationInTest % users.length]; // a different person every arrival
  const token = login(user);
  if (!token) return;
  openDashboard(user, token);
  sleep(1);                    // reads the page, then clicks "Check in"
  checkIn(user, token);
}
export const handleSummary = summary(__ENV.NAME || 'morning-rush');
