import { readFile, access } from 'node:fs/promises';
import { constants } from 'node:fs';
import { resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { spawnSync } from 'node:child_process';

const root = fileURLToPath(new URL('../', import.meta.url));
const errors = [];
const envPath = new URL('../.env.production', import.meta.url);
const env = {};
try {
  const raw = await readFile(envPath, 'utf8');
  for (const lineRaw of raw.split(/\r?\n/)) {
    const line = lineRaw.trim();
    if (!line || line.startsWith('#')) continue;
    const match = line.match(/^([A-Za-z_][A-Za-z0-9_]*)=(.*)$/);
    if (!match) continue;
    env[match[1]] = match[2].trim().replace(/^(['"])(.*)\1$/, '$2');
  }
} catch (error) {
  if (error.code === 'ENOENT') errors.push('Create .env.production from .env.production.example.');
  else throw error;
}

for (const key of ['MSSQL_SA_PASSWORD','MSSQL_PID','MSSQL_APP_USER','MSSQL_APP_PASSWORD','JWT_SECRET','PUBLIC_ORIGIN']) {
  if (!env[key]) errors.push(`${key} is required.`);
}
if ((env.MSSQL_SA_PASSWORD || '').length < 16) errors.push('MSSQL_SA_PASSWORD must be at least 16 characters.');
if ((env.MSSQL_APP_PASSWORD || '').length < 16) errors.push('MSSQL_APP_PASSWORD must be at least 16 characters.');
if ((env.MSSQL_SA_PASSWORD || '') === env.MSSQL_APP_PASSWORD) errors.push('SQL admin and application passwords must be different.');
if (!['Standard','Enterprise'].includes(env.MSSQL_PID)) errors.push('MSSQL_PID must match a licensed production SQL Server edition (Standard or Enterprise).');
if (Buffer.byteLength(env.JWT_SECRET || '', 'utf8') < 32) errors.push('JWT_SECRET must be at least 32 bytes.');
if (/REPLACE|CHANGE.?ME|EXAMPLE|PASSWORD123/i.test([env.MSSQL_SA_PASSWORD,env.MSSQL_APP_PASSWORD,env.JWT_SECRET].join(' ')))
  errors.push('One or more secret values still look like placeholders.');
try {
  const origin = new URL(env.PUBLIC_ORIGIN);
  if (origin.protocol !== 'https:' || origin.username || origin.password || origin.pathname !== '/' || origin.search || origin.hash)
    errors.push('PUBLIC_ORIGIN must be an HTTPS origin without path, query or fragment.');
} catch { errors.push('PUBLIC_ORIGIN must be a valid HTTPS origin.'); }
if (Boolean(env.BOOTSTRAP_ADMIN_EMAIL) !== Boolean(env.BOOTSTRAP_ADMIN_PASSWORD))
  errors.push('BOOTSTRAP_ADMIN_EMAIL and BOOTSTRAP_ADMIN_PASSWORD must be set together or both omitted.');

for (const cert of ['deploy/nginx/certs/fullchain.pem','deploy/nginx/certs/privkey.pem']) {
  try { await access(resolve(root, cert), constants.R_OK); }
  catch { errors.push(`TLS file is missing or unreadable: ${cert}`); }
}
const migrationCheck = spawnSync(process.execPath, [resolve(root, 'scripts/check-migrations.mjs')], { encoding: 'utf8' });
if (migrationCheck.status !== 0) errors.push('EF Core migration validation failed: ' + (migrationCheck.stderr || migrationCheck.stdout || 'Migration and ModelSnapshot are required.').trim());

if (errors.length) {
  for (const error of errors) process.stderr.write(`ERROR: ${error}\n`);
  process.exitCode = 1;
} else {
  process.stdout.write('Production preflight passed. Secret values were not displayed.\n');
}
