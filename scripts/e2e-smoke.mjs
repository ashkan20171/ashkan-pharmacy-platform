const base = (process.env.WEB_BASE_URL || 'http://localhost:3000').replace(/\/$/, '');
const timeoutMs = Number(process.env.SMOKE_TIMEOUT_MS || 8000);
const checks = [];
async function check(name, path, expectedStatus, validate = () => true) {
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), timeoutMs);
  try {
    const response = await fetch(`${base}${path}`, { method:'GET', headers:{Accept:'application/json'}, redirect:'manual', signal:controller.signal });
    let payload = null;
    if ((response.headers.get('content-type') || '').includes('application/json')) payload = await response.json();
    const passed = response.status === expectedStatus && validate(payload, response);
    checks.push({name, passed, status:response.status, expectedStatus});
    console.log(`${passed ? 'PASS' : 'FAIL'} ${name} (${response.status}; expected ${expectedStatus})`);
  } catch (error) {
    checks.push({name, passed:false, error:error.message});
    console.error(`FAIL ${name}: ${error.message}`);
  } finally { clearTimeout(timer); }
}
await check('Storefront responds','/',200,(_p,r)=>(r.headers.get('content-type')||'').includes('text/html'));
await check('Web readiness includes API and database','/api/health',200,p=>p?.status==='ready'&&p?.api==='available');
await check('Public product catalogue is reachable through BFF','/api/backend/api/products?page=1&pageSize=5',200,p=>Array.isArray(p?.items)&&Number.isFinite(p?.total));
await check('Public categories are reachable through BFF','/api/backend/api/categories',200,p=>Array.isArray(p));
await check('Admin dashboard rejects anonymous requests','/api/backend/api/admin/dashboard',401);
await check('Raw authentication endpoint is not exposed through generic proxy','/api/backend/api/auth/login',404);
const failed=checks.filter(x=>!x.passed);
console.log(`\\n${checks.length-failed.length}/${checks.length} live smoke checks passed.`);
if(failed.length) process.exitCode=1;
