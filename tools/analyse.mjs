// Summarises one or more read-save JSON files: supply of required tools, how often linked groups ship, market health.
// node tools/analyse.mjs <market.json>... [--years]
// Give several checkpoints of one game as a single argument joined with + (a.json+b.json): the game forgets dead products, so one late save undercounts early years.
import fs from 'node:fs'; import { rules } from './lib.mjs';
const links = [...rules.links, ...rules.newGroups.map(g => ({ tier: g.tier, product: g.product, group: g.name, add: g.requires }))];
const files = process.argv.slice(2).filter(a => !a.startsWith('--'));
for (const f of files) {
  const parts = f.split('+').map(x => JSON.parse(fs.readFileSync(x))), m = parts.at(-1), merged = new Map();
  // Later checkpoints win, except for tools: the game drops a tool from its users' lists once the tool itself is deleted.
  for (const p of parts.flatMap(x => x.products)) merged.set(p.id, { ...p, tools: [...new Set([...(merged.get(p.id)?.tools ?? []), ...p.tools])] });
  m.products = [...merged.values()];
  const by = new Map(m.products.map(p => [p.id, p])), of = t => m.products.filter(p => p.type === t);
  const G = n => ({ '3D Graphics': '3D' }[n] ?? n), has = (p, g) => p.groups.includes(g);
  console.log(`\n=== ${f}: ${m.date}, ${m.products.length} products, ${m.companies.filter(c => !c.bankrupt && !c.player).length} living AI companies of ${m.companies.length}`);
  console.log('Required tool            made  first   last  longest gap  years without a pickable one (from first)');
  for (const t of [...new Set(links.flatMap(l => l.add))]) {
    const r = of(t).filter(p => !p.inHouse).map(p => p.release).sort((a, b) => a - b); if (!r.length) { console.log(t.padEnd(32), 'NONE'); continue; }
    const seq = [...r, m.date], gaps = seq.slice(1).map((x, i) => x - seq[i]);
    console.log(t.padEnd(32), String(r.length).padStart(3), r[0].toFixed(1), r.at(-1).toFixed(1), Math.max(...gaps).toFixed(1).padStart(6), gaps.reduce((a, g) => a + Math.max(0, g - 5), 0).toFixed(1).padStart(8));
  }
  console.log('Linked group                                                    products since usable  with group  all paid  +own/known');
  for (const l of links) {
    const ps = of(l.product), w = ps.filter(p => has(p, l.group)), first = Math.min(...w.map(p => p.release)), since = ps.filter(p => p.release >= first);
    const known = w.filter(p => p.tools.length);            // archived products lose their list
    // p.tools only holds tools that were PAID for: own, group and 25%-owned products are free and leave no trace (Company.PayForLicenses / SoftwareProduct.HasToPay).
    const own = (p, a) => of(a).some(q => q.dev === p.dev && q.release < p.release && p.release - q.release < 9);
    const paid = known.filter(p => l.add.every(a => p.tools.some(t => by.get(t)?.type === a)));
    const full = known.filter(p => l.add.every(a => p.tools.some(t => by.get(t)?.type === a) || own(p, a)));
    console.log(`T${l.tier} ${l.product} / ${l.group}`.padEnd(62), String(ps.length).padStart(4), String(since.length).padStart(5), String(w.length).padStart(8), `${paid.length}`.padStart(6), `${full.length}/${known.length}`.padStart(9), Number.isFinite(first) ? 'first ' + first.toFixed(1) : '');
  }
  if (process.argv.includes('--years')) { const y = {}; for (const p of m.products) { const k = Math.floor(p.release / 5) * 5; y[k] = (y[k] ?? 0) + 1; } console.log('released per 5 years', JSON.stringify(y)); }
}
