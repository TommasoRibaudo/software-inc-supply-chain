// Writes requirements-map.html: every "product needs tool" link in the installed mods, with the ones from rules/links.json highlighted.
import fs from 'node:fs'; import path from 'node:path';
import { ROOT, rules, loadAll } from './lib.mjs';
const { types, versions } = loadAll(), PACK = { 1: 'Supply Chain Links', 2: 'Supply Chain Links', 3: 'Supply Chain Strict', 4: 'Supply Chain Hardware' };
const E = [];
for (const t of types.values()) for (const g of t.groups) for (const d of g.deps) E.push({ p: t.name, g: g.name, t: d, must: !g.optional, ours: false, ok: true, src: { base: 'Base game', HE: 'Hardware Expansion', SE: 'Software Expansion', GE: 'Gaming Expansion' }[t.mod] });
for (const l of [...rules.links, ...rules.newGroups.map(g => ({ ...g, group: g.name, add: g.requires, isNew: true }))]) for (const d of l.add)
  E.push({ p: l.product, g: l.group, t: d, must: l.tier > 2, ours: true, isNew: !!l.isNew, ok: types.has(l.product) && types.has(d) && (!!l.isNew || types.get(l.product).groups.some(g => g.name === l.group)), src: PACK[l.tier] });
const ours = E.filter(e => e.ours), ok = ours.filter(e => e.ok), old = E.filter(e => !e.ours), dead = ours.filter(e => !e.ok);
const html = fs.readFileSync(path.join(ROOT, 'tools/map-template.html'), 'utf8')
  .replace('/*DATA*/[]', () => JSON.stringify(E)).replaceAll('{{OURS}}', ours.length).replaceAll('{{OLD}}', old.length)
  .replace('{{STATUS}}', dead.length ? `${ok.length} of ours work today. The other ${dead.length} attach to something an expansion update removed or renamed, so the game ignores them.` : `All of ours match the installed expansions (Hardware ${versions.HE}, Software ${versions.SE}, Gaming ${versions.GE}).`)
  .replace('{{DASH}}', dead.length ? ' Dashed means it no longer works.' : '').replace('{{NOWBTN}}', dead.length ? '<button data-f="now" aria-pressed="false">Working today</button>' : '')
  .replace('{{DEADSEC}}', dead.length ? '<h2>Ours, stopped by an expansion update</h2><div id="t2"></div>' : '');
fs.writeFileSync(path.join(ROOT, 'requirements-map.html'), html);
console.log({ ours: ours.length, working: ok.length, broken: dead.length, original: old.length });
