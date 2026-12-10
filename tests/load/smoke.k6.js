import http from 'k6/http';
import { check, sleep } from 'k6';

// Smoke / load test for SmartGear Online.
// Run: k6 run tests/load/smoke.k6.js
// Set BASE_URL to the target environment (defaults to localhost:8080).
export const options = {
  stages: [
    { duration: '30s', target: 20 },   // ramp up
    { duration: '1m', target: 20 },    // sustain
    { duration: '30s', target: 0 },    // ramp down
  ],
  thresholds: {
    http_req_duration: ['p(95)<500'],  // 95% of requests under 500ms
    http_req_failed:   ['rate<0.01'],  // under 1% errors
  },
};

const BASE_URL = __ENV.BASE_URL || 'http://localhost:8080';

export default function () {
  // Homepage
  let res = http.get(`${BASE_URL}/`);
  check(res, { 'homepage status is 200': (r) => r.status === 200 });

  // Product catalogue (public read)
  res = http.get(`${BASE_URL}/Product`);
  check(res, { 'catalogue status is 200': (r) => r.status === 200 });

  // Health check (uptime / load-balancer target)
  res = http.get(`${BASE_URL}/health`);
  check(res, { 'health status is 200': (r) => r.status === 200 });

  sleep(1);
}
