# Phase 11 — Session Hardening & Release Quality

## Scope

- Strict same-origin validation for session creation/deletion and every state-changing BFF proxy request.
- Reject `Sec-Fetch-Site: cross-site` for state-changing requests.
- Validate JWT expiry at the BFF boundary; expired or malformed sessions are cleared and receive HTTP 401.
- Return only display roles from the session endpoint. These decoded claims are informational; ASP.NET Core validates the JWT signature and performs all authorization.
- Add a same-origin readiness endpoint that checks the API's `/health/ready` endpoint.
- Add automated Node.js security contract tests.

## Run tests

```bash
npm test
```

## Readiness probe

Open `/api/health`. A healthy response means Next.js can reach the API and the API reports database readiness. HTTP 503 means the dependency chain is not ready.

## Security notes

- Keep `API_INTERNAL_URL` server-side only; do not prefix it with `NEXT_PUBLIC_`.
- Use HTTPS in production so the session cookie is Secure.
- The BFF's JWT payload decoding is not signature verification. Never use `/api/session` roles as an authorization decision; all privileged endpoints must continue to enforce ASP.NET Core policies/roles.
- Cross-origin state-changing calls are intentionally rejected, including requests without an Origin header. If a non-browser client must call the API, use a separately authenticated server-to-server integration rather than weakening the browser BFF.
- Rotate JWT signing secrets and invalidate existing sessions when responding to suspected compromise.
