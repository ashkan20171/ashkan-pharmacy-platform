import test from 'node:test';
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';

const source = await readFile(new URL('../scripts/e2e-smoke.mjs', import.meta.url), 'utf8');

test('live smoke suite covers storefront, readiness, catalogue and categories', () => {
  for (const phrase of [
    'Storefront responds',
    'Web readiness includes API and database',
    'Public product catalogue is reachable through BFF',
    'Public categories are reachable through BFF'
  ]) assert.ok(source.includes(phrase));
});

test('live smoke suite verifies anonymous admin denial and auth proxy isolation', () => {
  assert.ok(source.includes("'Admin dashboard rejects anonymous requests','/api/backend/api/admin/dashboard',401"));
  assert.ok(source.includes("'Raw authentication endpoint is not exposed through generic proxy','/api/backend/api/auth/login',404"));
});

test('live smoke suite bounds requests and reports failures', () => {
  assert.ok(source.includes('AbortController'));
  assert.ok(source.includes('SMOKE_TIMEOUT_MS'));
  assert.ok(source.includes('process.exitCode=1'));
});
