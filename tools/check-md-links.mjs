// Usage: node tools/check-md-links.mjs <dir>... ; prints dead relative Markdown links, file:/// links; exit 1 if any.
import { readdirSync, readFileSync, existsSync, statSync } from 'node:fs';
import { join, dirname, resolve } from 'node:path';
const skip = new Set(['raw', 'node_modules', 'bin', 'obj', '.git']);
const files = [];
const walk = d => { for (const n of readdirSync(d)) { if (skip.has(n)) continue; const p = join(d, n); statSync(p).isDirectory() ? walk(p) : n.endsWith('.md') && files.push(p); } };
for (const d of process.argv.slice(2)) walk(d);
let bad = 0;
for (const f of files) {
  const lines = readFileSync(f, 'utf8').split(/\r?\n/);
  lines.forEach((l, i) => { for (const m of l.matchAll(/\]\(([^)\s]+)\)/g)) {
    const t = m[1].split('#')[0];
    if (!t || /^(https?:|mailto:)/.test(t)) continue;
    if (t.startsWith('file:') || !existsSync(resolve(dirname(f), decodeURIComponent(t)))) { console.log(`${f}:${i + 1}: ${m[1]}`); bad++; }
  } });
}
console.log(`${files.length} files, ${bad} dead links`);
process.exit(bad ? 1 : 0);
