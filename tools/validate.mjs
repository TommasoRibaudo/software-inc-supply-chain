// Checks rules/links.json against the installed mods. Exit code 1 on any failure.
import { rules, loadAll } from './lib.mjs'; import { pathToFileURL } from 'node:url';
const FLOOR = { Network: 1985, '3D': 1985 };   // year the operating system group that unlocks this specialization appears
export function validate(data = loadAll()) {
  const { types, makers, forced } = data, err = [], warn = [], graph = [];
  const links = [...rules.links, ...rules.newGroups.map(g => ({ tier: g.tier, product: g.product, group: g.name, add: g.requires, isNew: g }))];
  const seen = new Set(), extra = new Map();
  for (const l of links) {
    const at = `tier ${l.tier}: ${l.product} / ${l.group}`, p = types.get(l.product);
    if (seen.has(l.product + l.group)) err.push(`${at}: listed twice`); seen.add(l.product + l.group);
    if (!p) { err.push(`${at}: no such product`); continue; }
    let g = p.groups.find(x => x.name === l.group);
    if (l.isNew) {
      if (g) err.push(`${at}: group already exists`);
      if (p.groups.some(x => x.spec === l.isNew.spec)) err.push(`${at}: ${l.product} already has a ${l.isNew.spec} group`);
      for (const x of [l.isNew, ...l.isNew.features]) if (x.submarkets.length !== p.submarkets) err.push(`${at}: ${x.name} has ${x.submarkets.length} submarkets, the product has ${p.submarkets}`);
      g = { spec: l.isNew.spec, optional: true, unlock: null, deps: [] };
    }
    if (!g) { err.push(`${at}: no such group (has: ${p.groups.map(x => x.name).join(', ')})`); continue; }
    if (g.optional !== (l.tier < 3)) err.push(`${at}: tier ${l.tier} but the group is ${g.optional ? 'optional' : 'mandatory'}`);
    const deps = [...new Set([...g.deps, ...l.add])];
    if (deps.length > 4) err.push(`${at}: ${deps.length} required types, the limit is 4`);
    const usable = Math.max(p.unlock ?? 0, g.unlock ?? 0, p.os ? FLOOR[g.spec] ?? 0 : 0);
    for (const d of l.add) {
      const t = types.get(d); if (!t) { err.push(`${at}: ${d} does not exist`); continue; }
      const same = t.groups.find(x => x.spec === g.spec);
      if (!same) err.push(`${at}: ${d} has no ${g.spec} group`); else if (same.optional || same.cats.length) (g.optional ? warn : err).push(   // the game then skips the group, or the player picks another tool
        `${at}: the ${g.spec} group of ${d} is not on every product`);
      const from = Math.max(t.unlock ?? 0, ...t.groups.filter(x => !x.optional && t.os).map(x => FLOOR[x.spec] ?? 0));
      if (from > Math.max(usable, 1980)) err.push(`${at}: ${d} exists from ${from}, the group is usable from ${usable}`);
      if (!makers.has(d)) err.push(`${at}: no company type makes ${d}`);
      if (g.deps.includes(d)) warn.push(`${at}: upstream already requires ${d}`);
      if (!g.optional && !forced.has(d)) warn.push(`${at}: ${d} is required but not forced at game start`);
      graph.push([l.product, l.group, d, l.tier, g.optional]);
    }
    if (!g.optional) extra.set(l.product, [...(extra.get(l.product) ?? []), ...l.add]);
  }
  // Mandatory chains: no cycle, and no more than three hops through links added here.
  const need = n => [...new Set([...(types.get(n)?.groups.filter(g => !g.optional).flatMap(g => g.deps) ?? []), ...(extra.get(n) ?? [])])];
  const walk = (n, trail) => { if (trail.includes(n)) { err.push(`mandatory cycle: ${[...trail.slice(trail.indexOf(n)), n].join(' -> ')}`); return 0; } return 1 + Math.max(0, ...need(n).map(d => walk(d, [...trail, n]))); };
  for (const n of types.keys()) walk(n, []);
  for (const n of extra.keys()) { const h = walk(n, []) - 1; if (h > 3) warn.push(`${n}: mandatory chain is ${h} hops deep`); }
  if (rules.split && !data.parts.length) err.push(`split: ${rules.split.product} does not exist`);
  for (const m of rules.split?.makers ?? []) for (const n of m.types) if (!types.has(n)) err.push(`split: ${m.name} makes ${n}, which does not exist`);
  for (const p of data.parts) if (!makers.has(p.name)) err.push(`split: nobody makes ${p.name}`);
  for (const n of rules.guarantor.types) if (!types.has(n)) err.push(`guarantor: ${n} does not exist`);
  return { err: [...new Set(err)], warn, graph };
}
if (import.meta.url === pathToFileURL(process.argv[1]).href) {
  const { err, warn, graph } = validate();
  for (const [p, g, d, t, o] of graph) console.log(`T${t} ${p} [${g}${o ? '' : ', mandatory'}] -> ${d}`);
  for (const w of warn) console.log('warning:', w); for (const e of err) console.log('ERROR:', e);
  console.log(`${graph.length} links, ${warn.length} warnings, ${err.length} errors`); process.exit(err.length ? 1 : 0);
}
