/** Security helpers for the Node.js BFF. Decoded JWT claims are informational only;
 * authorization is always enforced by the ASP.NET Core API after signature validation.
 */
export function isSameOriginRequest(request) {
  const origin = request.headers.get('origin');
  if (!origin) return false;
  try {
    const requestUrl = new URL(request.url);
    const originUrl = new URL(origin);
    return originUrl.origin === requestUrl.origin;
  } catch {
    return false;
  }
}

export function isCrossSiteFetch(request) {
  return request.headers.get('sec-fetch-site') === 'cross-site';
}

export function decodeJwtPayload(token) {
  try {
    const parts = token.split('.');
    if (parts.length !== 3) return null;
    return JSON.parse(Buffer.from(parts[1], 'base64url').toString('utf8'));
  } catch {
    return null;
  }
}

export function isJwtExpired(token, nowSeconds = Math.floor(Date.now() / 1000)) {
  const payload = decodeJwtPayload(token);
  return !payload || !Number.isFinite(payload.exp) || payload.exp <= nowSeconds;
}

export function readDisplayRoles(token) {
  const payload = decodeJwtPayload(token);
  if (!payload) return [];
  const value = payload.role || payload.roles || payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] || [];
  return Array.isArray(value) ? value.filter(x => typeof x === 'string') : typeof value === 'string' ? [value] : [];
}
