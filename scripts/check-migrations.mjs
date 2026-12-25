import { readdir, readFile } from 'node:fs/promises';
import { resolve, basename } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = fileURLToPath(new URL('../', import.meta.url));
const dir = resolve(root, 'backend/src/Ashkan.Pharmacy.Infrastructure/Migrations');
const errors = [];
let files = [];
try { files = await readdir(dir); } catch { errors.push('EF Core Migrations directory is missing.'); }
const migrationFiles = files.filter((name) => name.endsWith('.cs') && !name.endsWith('.Designer.cs') && !name.endsWith('ModelSnapshot.cs'));
const snapshots = files.filter((name) => name.endsWith('ModelSnapshot.cs'));
if (!migrationFiles.length) errors.push('No concrete migration class was found.');
if (!snapshots.length) errors.push('No EF Core model snapshot was found.');
for (const name of migrationFiles) {
  const source = await readFile(resolve(dir, name), 'utf8');
  if (!/\[Migration\s*\(/.test(source) || !/\bclass\s+\w+\s*:\s*Migration\b/.test(source))
    errors.push(`${basename(name)} is not a concrete EF Core Migration class.`);
  if (!/protected\s+override\s+void\s+Up\s*\(/.test(source) || !/protected\s+override\s+void\s+Down\s*\(/.test(source))
    errors.push(`${basename(name)} must implement both Up and Down.`);
  if (/TODO|throw\s+new\s+NotImplementedException/.test(source))
    errors.push(`${basename(name)} contains unfinished migration code.`);
}
if (errors.length) {
  for (const error of errors) process.stderr.write(`ERROR: ${error}\n`);
  process.exitCode = 1;
} else process.stdout.write(`Migration source check passed (${migrationFiles.length} migration(s), ${snapshots.length} snapshot(s)).\n`);
