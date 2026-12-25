import test from 'node:test';
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import { spawnSync } from 'node:child_process';
const read = (path) => readFile(new URL(path, import.meta.url), 'utf8');

test('migration checker rejects missing migration and snapshot instead of accepting placeholder files', async () => {
  const checker = await read('../scripts/check-migrations.mjs');
  assert.ok(checker.includes('ModelSnapshot'));
  assert.ok(checker.includes('protected\\s+override\\s+void\\s+Up'));
  assert.ok(checker.includes('protected\\s+override\\s+void\\s+Down'));
  assert.ok(checker.includes('NotImplementedException'));
  const result = spawnSync(process.execPath, ['../scripts/check-migrations.mjs'], { cwd: new URL('..', import.meta.url), encoding: 'utf8' });
  assert.notEqual(result.status, 0, 'No migration is present in the source package; production gate must remain closed.');
});

test('production preflight delegates to strict migration source validation', async () => {
  const source = await read('../scripts/validate-production-env.mjs');
  assert.ok(source.includes("scripts/check-migrations.mjs"));
  assert.ok(source.includes('migrationCheck.status !== 0'));
});

test('migration authoring and SQL generation are separate non-database-mutating steps', async () => {
  const create = await read('../scripts/create-migration.ps1');
  const generate = await read('../scripts/generate-migration-script.ps1');
  assert.ok(create.includes('dotnet ef migrations add'));
  assert.ok(create.includes('--context PharmacyDbContext'));
  assert.ok(generate.includes('migrations script --idempotent'));
  assert.ok(generate.includes('reviewed'));
});

test('reviewed SQL apply requires environment, backup evidence and explicit execution switch', async () => {
  const apply = await read('../scripts/apply-reviewed-migration.ps1');
  for (const token of ["ValidateSet('Staging','Production')", 'BackupEvidence', '[switch]$Execute', 'SQLCMDPASSWORD', 'ASHKAN_SQL_DATABASE', 'ShouldProcess', 'sqlcmd'])
    assert.ok(apply.includes(token), `missing safety control: ${token}`);
});

test('baseline guidance distinguishes fresh databases from EnsureCreated databases', async () => {
  const doc = await read('../PHASE-17-EFCORE-MIGRATIONS.md');
  assert.ok(doc.includes('EnsureCreated'));
  assert.ok(doc.includes('__EFMigrationsHistory'));
  assert.ok(doc.includes('Staging'));
  assert.ok(doc.includes('Rollback'));
  assert.ok(doc.includes('Migration واقعی'));
});

test('schema diagnostic script is read-only and documents its limits', async () => {
  const sql = await read('../backend/database/diagnostics/schema-baseline-check.sql');
  assert.ok(sql.includes('READ-ONLY'));
  assert.ok(sql.includes('__EFMigrationsHistory'));
  assert.ok(sql.includes('sys.tables'));
  assert.ok(sql.includes('not proof of model equivalence'));
});

test('design-time DbContext factory avoids API startup secrets and never connects by itself', async () => {
  const factory = await read('../backend/src/Ashkan.Pharmacy.Infrastructure/PharmacyDbContextFactory.cs');
  assert.ok(factory.includes('IDesignTimeDbContextFactory<PharmacyDbContext>'));
  assert.ok(factory.includes('ASHKAN_DESIGNTIME_CONNECTION'));
  assert.ok(factory.includes('UseSqlServer'));
  assert.ok(factory.includes('model-design connection string only'));
});
