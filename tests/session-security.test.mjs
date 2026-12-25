import test from 'node:test';
import assert from 'node:assert/strict';
import { isSameOriginRequest, isCrossSiteFetch, decodeJwtPayload, isJwtExpired, readDisplayRoles } from '../lib/session-security.js';

function fakeJwt(payload) {
  const part = Buffer.from(JSON.stringify(payload)).toString('base64url');
  return `header.${part}.signature`;
}
function request(url, headers = {}) { return new Request(url, { headers }); }

test('requires exact same-origin header for state-changing session operations', () => {
  assert.equal(isSameOriginRequest(request('https://shop.example/api/session', { origin: 'https://shop.example' })), true);
  assert.equal(isSameOriginRequest(request('https://shop.example/api/session', { origin: 'https://evil.example' })), false);
  assert.equal(isSameOriginRequest(request('https://shop.example/api/session')), false);
});

test('detects browser cross-site fetch metadata', () => {
  assert.equal(isCrossSiteFetch(request('https://shop.example/api/backend/orders', { 'sec-fetch-site': 'cross-site' })), true);
  assert.equal(isCrossSiteFetch(request('https://shop.example/api/backend/orders', { 'sec-fetch-site': 'same-origin' })), false);
});

test('decodes JWT payload defensively', () => {
  assert.deepEqual(decodeJwtPayload(fakeJwt({ sub: 'user-1' })), { sub: 'user-1' });
  assert.equal(decodeJwtPayload('not-a-jwt'), null);
});

test('treats missing, malformed and expired exp claims as expired', () => {
  assert.equal(isJwtExpired(fakeJwt({ exp: 200 }), 100), false);
  assert.equal(isJwtExpired(fakeJwt({ exp: 100 }), 100), true);
  assert.equal(isJwtExpired(fakeJwt({ sub: 'no-exp' }), 100), true);
  assert.equal(isJwtExpired('broken', 100), true);
});

test('extracts role claims for display without granting authorization', () => {
  assert.deepEqual(readDisplayRoles(fakeJwt({ role: ['Admin', 'Pharmacist'] })), ['Admin', 'Pharmacist']);
  assert.deepEqual(readDisplayRoles(fakeJwt({ roles: 'Customer' })), ['Customer']);
  assert.deepEqual(readDisplayRoles(fakeJwt({ role: 42 })), []);
});
