// Does the game accept the packs together? The same rule as its own check when you tick a pack in New Game:
// every product a company type makes must exist once all ticked packs are combined, and so must every tool a product needs. Stops the build if not.
import fs from 'node:fs'; import path from 'node:path'; import { fileURLToPath } from 'node:url';
import { ROOT, rules, read } from './lib.mjs';
const files = (d, sub) => { const p = path.join(d, sub); return fs.existsSync(p) ? fs.readdirSync(p).map(f => path.join(p, f)) : []; };
const name = (t, key) => t.match(new RegExp(`^\\s*${key}\\s+"?([^"\\r\\n]+?)"?\\s*$`, 'm'))?.[1];
function combine(dirs) {
  const software = new Set(), companies = new Map(), tools = [];
  for (const d of dirs) {
    for (const f of files(d, 'SoftwareTypes').filter(f => f.endsWith('.tyd'))) { const t = read(f), n = name(t, 'Name'); /^\s*Override\s+"?Delete/m.test(t) ? software.delete(n) : software.add(n); for (const m of t.matchAll(/^\s*Dependencies\s+(\[[^\]]*\]|"[^"]*")/gm)) for (const x of m[1].matchAll(/"([^"]+)"/g)) tools.push([n, x[1]]); }
    for (const f of files(d, 'CompanyTypes')) if (path.basename(f) === 'delete.txt') read(f).split(/\r?\n/).filter(Boolean).forEach(n => companies.delete(n.trim()));
    for (const f of files(d, 'CompanyTypes').filter(f => f.endsWith('.tyd'))) { const t = read(f); companies.set(name(t, 'Specialization'), t); }
  }
  const err = tools.filter(([n, x]) => software.has(n) && !software.has(x)).map(([n, x]) => `"${x}", which "${n}" needs, does not exist`);
  for (const [c, t] of companies) for (const m of t.matchAll(/\bSoftware\s+"([^"]+)"/g)) if (!software.has(m[1])) err.push(`"${m[1]}" in company type "${c}" does not exist`);
  return { err: [...new Set(err)], software: software.size, companies: companies.size };
}
export function checkPacks(dist = path.join(ROOT, 'dist')) {
  const base = path.join(ROOT, 'research/base-game'), up = k => path.join(rules.workshop, rules.upstream[k]), all = [];
  for (const packs of [['Supply Chain Links'], ['Supply Chain Strict'], ['Supply Chain Hardware'], ['Supply Chain Links', 'Supply Chain Hardware'], ['Supply Chain Strict', 'Supply Chain Hardware']]) {
    // With only what the packs need, and with every expansion on
    const need = new Set(packs.flatMap(p => rules.packs[p].needs));
    for (const ks of [Object.keys(rules.upstream).filter(k => need.has(k)), Object.keys(rules.upstream)]) {
      const r = combine([base, ...ks.map(up), ...packs.map(p => path.join(dist, p))]);
      if (!r.software || !r.companies) all.push('nothing to check: wrong folder?');
      r.err.forEach(e => all.push(`${[...ks, ...packs].join(' + ')}: ${e}`));
    }
  }
  return [...new Set(all)];
}
if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) { const e = checkPacks(process.argv[2]); console.log(e.join('\n') || 'All packs can be switched on together'); process.exit(e.length ? 1 : 0); }
