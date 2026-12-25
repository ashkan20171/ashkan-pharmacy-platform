import test from 'node:test';
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import { isSameOriginRequest, isCrossSiteFetch, isJwtExpired, readDisplayRoles } from '../lib/session-security.js';

function jwt(payload) {
  return `header.${Buffer.from(JSON.stringify(payload)).toString('base64url')}.signature`;
}

test('same-origin validation rejects absent, malformed and foreign origins', () => {
  const request = (url, origin) => new Request(url, { headers: origin ? { origin } : {} });
  assert.equal(isSameOriginRequest(request('https://shop.example/api', 'https://shop.example')), true);
  assert.equal(isSameOriginRequest(request('https://shop.example/api', 'https://evil.example')), false);
  assert.equal(isSameOriginRequest(request('https://shop.example/api', undefined)), false);
  assert.equal(isSameOriginRequest(request('https://shop.example/api', 'not-a-url')), false);
});

test('cross-site fetch metadata is detected', () => {
  const cross = new Request('https://shop.example/api', { headers: { 'sec-fetch-site': 'cross-site' } });
  const same = new Request('https://shop.example/api', { headers: { 'sec-fetch-site': 'same-origin' } });
  assert.equal(isCrossSiteFetch(cross), true);
  assert.equal(isCrossSiteFetch(same), false);
});

test('JWT expiration fails closed for malformed or missing exp claims', () => {
  assert.equal(isJwtExpired('not-a-jwt'), true);
  assert.equal(isJwtExpired(jwt({ sub: '1' }), 100), true);
  assert.equal(isJwtExpired(jwt({ exp: 100 }), 100), true);
  assert.equal(isJwtExpired(jwt({ exp: 101 }), 100), false);
});

test('display roles are extracted as strings only and remain display-only', () => {
  assert.deepEqual(readDisplayRoles(jwt({ role: ['Admin', 7, 'Pharmacist'] })), ['Admin', 'Pharmacist']);
  assert.deepEqual(readDisplayRoles(jwt({ roles: 'Customer' })), ['Customer']);
  assert.deepEqual(readDisplayRoles('broken'), []);
});

test('BFF source enforces secure cookie and blocks direct auth proxying', async () => {
  const session = await readFile(new URL('../app/api/session/route.js', import.meta.url), 'utf8');
  const proxy = await readFile(new URL('../app/api/backend/[...path]/route.js', import.meta.url), 'utf8');
  assert.match(session, /httpOnly:\s*true/);
  assert.match(session, /sameSite:\s*'strict'/);
  assert.match(session, /secure:\s*process\.env\.NODE_ENV === 'production'/);
  assert.match(proxy, /path\[1\]\s*===\s*'auth'/);
  assert.match(proxy, /Authorization', `Bearer \$\{token\}`/);
  assert.doesNotMatch(proxy, /localStorage|sessionStorage/);
});

test('health endpoint is no-store and fails with 503 when upstream is unavailable', async () => {
  const health = await readFile(new URL('../app/api/health/route.js', import.meta.url), 'utf8');
  assert.match(health, /Cache-Control/);
  assert.match(health, /status:\s*'unavailable'/);
  assert.match(health, /status:\s*503/);
  assert.match(health, /AbortSignal\.timeout/);
});
