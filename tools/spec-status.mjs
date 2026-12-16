// Prints each spec's status line and open/done task counts.
// Usage: node tools/spec-status.mjs [specs-dir]   (default: specs)
import { readdirSync, readFileSync, existsSync } from 'node:fs';
import { join } from 'node:path';

const dir = process.argv[2] ?? 'specs';
let open = 0, done = 0;
for (const name of readdirSync(dir, { withFileTypes: true }).filter(d => d.isDirectory()).map(d => d.name).sort()) {
  const spec = join(dir, name, 'spec.md');
  if (!existsSync(spec)) continue;
  const status = (readFileSync(spec, 'utf8').match(/^\*\*Status\*\*:\s*(.*)$/m)?.[1] ?? '(no status line)').replace(/\r/g, '');
  const tasksFile = join(dir, name, 'tasks.md');
  let o = 0, d = 0;
  if (existsSync(tasksFile)) {
    for (const line of readFileSync(tasksFile, 'utf8').split('\n')) {
      if (/^\s*- \[ \]/.test(line)) o++;
      else if (/^\s*- \[[xX]\]/.test(line)) d++;
    }
  }
  open += o; done += d;
  console.log(`${name}\topen ${o}\tdone ${d}\t${status.length > 120 ? status.slice(0, 117) + '...' : status}`);
}
console.log(`total\topen ${open}\tdone ${done}`);
