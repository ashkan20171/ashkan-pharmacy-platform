import test from 'node:test';
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';

const read = (path) => readFile(new URL(path, import.meta.url), 'utf8');

test('production compose publishes only the TLS reverse proxy and persists prescription files', async () => {
  const compose = await read('../docker-compose.production.yml');
  assert.ok(compose.includes('image: nginx:1.27-alpine'));
  assert.ok(compose.includes('"80:80"'));
  assert.ok(compose.includes('"443:443"'));
  assert.ok(compose.includes('prescription_files:/app/App_Data/prescriptions'));
  assert.ok(compose.includes('Database__EnsureCreatedOnStartup: "false"'));
  assert.ok(compose.includes('MSSQL_APP_USER'));
  assert.ok(compose.includes('ForwardedHeaders__KnownProxies__0: 172.30.0.10'));
  assert.ok(compose.includes('restart: unless-stopped'));
  assert.ok(!compose.includes('User Id=sa;'));
});

test('production Nginx enforces TLS redirect and forwards request metadata', async () => {
  const nginx = await read('../deploy/nginx/default.conf');
  assert.ok(nginx.includes('return 301 https://$host$request_uri'));
  assert.ok(nginx.includes('listen 443 ssl'));
  assert.ok(nginx.includes('ssl_protocols TLSv1.2 TLSv1.3'));
  assert.ok(nginx.includes('X-Forwarded-Proto https'));
  assert.ok(nginx.includes('X-Forwarded-For $proxy_add_x_forwarded_for'));
  assert.ok(nginx.includes('client_max_body_size 6m'));
});

test('API exposes liveness/readiness and structured JSON logs with trusted proxy support', async () => {
  const program = await read('../backend/src/Ashkan.Pharmacy.Api/Program.cs');
  assert.ok(program.includes('AddJsonConsole'));
  assert.ok(program.includes('UseForwardedHeaders'));
  assert.ok(program.includes('KnownProxies.Add'));
  assert.ok(program.includes('/health/live'));
  assert.ok(program.includes('/health/ready'));
});

test('all backend projects and container images target .NET 10', async () => {
  const paths = [
    '../backend/src/Ashkan.Pharmacy.Api/Ashkan.Pharmacy.Api.csproj',
    '../backend/src/Ashkan.Pharmacy.Application/Ashkan.Pharmacy.Application.csproj',
    '../backend/src/Ashkan.Pharmacy.Domain/Ashkan.Pharmacy.Domain.csproj',
    '../backend/src/Ashkan.Pharmacy.Infrastructure/Ashkan.Pharmacy.Infrastructure.csproj'
  ];
  for (const path of paths) {
    const source = await read(path);
    assert.ok(source.includes('TargetFramework>net10.0<'));
    assert.ok(!source.includes('Version="8.0.'));
  }
  const docker = await read('../backend/Dockerfile');
  assert.ok(docker.includes('dotnet/sdk:10.0'));
  assert.ok(docker.includes('dotnet/aspnet:10.0'));
});

test('production secrets and TLS private keys are excluded from git', async () => {
  const ignore = await read('../.gitignore');
  assert.ok(ignore.includes('.env.production'));
  assert.ok(ignore.includes('/deploy/nginx/certs/*.pem'));
  const sql = await read('../scripts/provision-app-login.sql');
  assert.ok(sql.includes('db_datareader'));
  assert.ok(sql.includes('db_datawriter'));
  assert.ok(!sql.includes('sysadmin'));
});

test('deployment guide blocks go-live without reviewed migrations and real TLS files', async () => {
  const doc = await read('../PHASE-16-PRODUCTION-DEPLOYMENT.md');
  assert.match(doc, /migration/i);
  assert.ok(doc.includes('fullchain.pem'));
  assert.ok(doc.includes('privkey.pem'));
  assert.ok(doc.includes('EnsureCreatedOnStartup=false'));
  assert.ok(doc.includes('Migration baseline'));
});
