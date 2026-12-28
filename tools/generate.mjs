// Builds dist/<pack>/ from rules/links.json and the installed mods. Add --install to copy the packs into the game's Mods folder.
import fs from 'node:fs'; import path from 'node:path';
import { ROOT, rules, loadAll, entries, read, close } from './lib.mjs'; import { validate } from './validate.mjs'; import { checkPacks } from './check-packs.mjs';
const data = loadAll(), { types, versions, dirs } = data, v = validate(data);
if (v.err.length) { console.error(v.err.join('\n')); process.exit(1); }
const q = s => `"${s}"`, ls = a => `[ ${a.join('; ')} ]`;
/** Set a group's Dependencies, leaving every other byte of the feature list alone. */
function setDeps(features, group, deps) {
  const g = entries(features, 0).map(x => ({ ...x, k: entries(features, x.start) })).find(x => x.k.find(y => y.key === 'Name')?.value.replace(/"/g, '') === group);
  const old = g.k.find(y => y.key === 'Dependencies'), line = `Dependencies ${ls(deps.map(q))}`;
  if (old) return features.slice(0, old.start) + line + features.slice(old.end);
  const n = g.k.find(y => y.key === 'Name'), ind = features.slice(features.lastIndexOf('\n', n.start) + 1, n.start);
  return features.slice(0, n.end) + '\n' + ind + line + features.slice(n.end);
}
const feat = (f, i) => `${i}{\n${i}    Name ${q(f.name)}\n${i}    Description ${q(f.description)}\n${f.unlock ? `${i}    Unlock ${f.unlock}\n` : ''}${i}    DevTime ${f.devTime}\n${i}    Level ${f.level}\n${i}    CodeArt 1\n${i}    Submarkets ${ls(f.submarkets)}\n${i}}\n`;
const groupText = g => `\n        {\n            Name ${q(g.name)}\n            Spec ${q(g.spec)}\n            Description ${q(g.description)}\n            Optional True\n            Dependencies ${ls(g.requires.map(q))}\n            DevTime ${g.devTime}\n            CodeArt ${g.codeArt}\n            Submarkets ${ls(g.submarkets)}\n            Features\n            [\n${g.features.map(f => feat(f, '                ')).join('')}            ]\n        }\n    ]`;
for (const [pack, def] of Object.entries(rules.packs)) {
  const out = path.join(ROOT, 'dist', pack); fs.rmSync(out, { recursive: true, force: true });
  const put = (rel, text) => { const f = path.join(out, rel); fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, text); };
  const touched = new Map(), copies = new Set(), added = new Map();   // added: the tools a product gets here
  for (const l of rules.links.filter(l => def.tiers.includes(l.tier))) {
    const t = types.get(l.product), g = t.groups.find(x => x.name === l.group);
    touched.set(l.product, setDeps(touched.get(l.product) ?? t.features, l.group, [...new Set([...g.deps, ...l.add])])); added.set(l.product, [...(added.get(l.product) ?? []), ...l.add]);
    if (t.mod === 'base') l.add.forEach(d => copies.add(d));
  }
  for (const g of rules.newGroups.filter(g => def.tiers.includes(g.tier))) {
    const f = touched.get(g.product) ?? types.get(g.product).features;
    touched.set(g.product, f.replace(/\s*\]$/, () => groupText(g))); added.set(g.product, [...(added.get(g.product) ?? []), ...g.requires]); if (types.get(g.product).mod === 'base') g.requires.forEach(d => copies.add(d));
  }
  if (def.split) {
    const sp = rules.split, dir = path.join(dirs[def.needs[0]], 'CompanyTypes'), from = read(path.join(dir, sp.addonsFrom + '.tyd')), a = from.search(/^\s*Addons\b/m), addons = from.slice(a, close(from, from.indexOf('[', a)));
    for (const p of data.parts) { put(`SoftwareTypes/${p.name}.tyd`, p.text); for (const g of new Set(types.get(p.name).nameGens)) put(`NameGenerators/${g}.txt`, fs.readFileSync(path.join(dirs[def.needs[0]], 'NameGenerators', g + '.txt'))); }
    put(`SoftwareTypes/SC ${sp.product}.tyd`, `SoftwareType\n{\n    Name ${q(sp.product)}\n    Override Delete\n}\n`);
    // Every company type of the expansion that makes the removed type has to go too, or the game refuses the pack
    const gone = fs.readdirSync(dir).map(f => read(path.join(dir, f))).filter(t => new RegExp(`\\bSoftware\\s+"${sp.product}"`).test(t)).map(t => t.match(/Specialization\s+"([^"]+)"/)[1]);
    put('CompanyTypes/delete.txt', gone.join('\n') + '\n'); sp.copies.forEach(c => copies.add(c));
    for (const c of sp.makers) put(`CompanyTypes/${c.name}.tyd`, `CompanyType\n{\n    Specialization ${q(c.name)}\n    PerYear ${c.perYear}\n    Min ${c.min}\n    Max ${c.max}\n    Frameworks False\n    Types\n    [\n${c.types.map(t => `        { Software ${q(t)}; Chance 1${t === c.force ? '; Force True' : ''} }\n`).join('')}    ]\n${addons}\n}\n`);
  }
  if (def.guarantor) {
    const c = rules.guarantor; c.types.forEach(t => copies.add(t));
    put(`CompanyTypes/${c.name}.tyd`, `CompanyType\n{\n    Specialization ${q(c.name)}\n    PerYear ${c.perYear}\n    Min ${c.min}\n    Max ${c.max}\n    Frameworks False\n    Types\n    [\n${c.types.map(t => `        { Software ${q(t)}; Chance 1${t === c.force ? '; Force True' : ''} }\n`).join('')}    ]\n}\n`);
  }
  // A mod is checked on its own when it loads, so every other mod's type it names comes along as an exact copy.
  for (const n of copies) if (def.split) continue; else types.get(n).mod === 'base' ? copies.delete(n) : [...types.get(n).groups.flatMap(g => g.deps), ...(added.get(n) ?? [])].forEach(d => copies.add(d));
  for (const n of copies) {
    const t = types.get(n); put(`SoftwareTypes/${path.basename(t.file)}`, fs.readFileSync(t.file));
    for (const g of new Set(t.nameGens)) { const f = path.join(dirs[t.mod], 'NameGenerators', g + '.txt'); if (fs.existsSync(f)) put(`NameGenerators/${g}.txt`, fs.readFileSync(f)); }
    for (const s of t.scripts) put(s, fs.readFileSync(path.join(dirs[t.mod], s)));
  }
  // A product can be both copied and changed: the game first collects all products, then applies all changes.
  for (const [n, f] of touched) { const t = types.get(n); for (const x of t.scripts) if (f.includes(x)) put(x, fs.readFileSync(path.join(dirs[t.mod], x))); put(`SoftwareTypes/SC ${n}.tyd`, `SoftwareType\n{\n    Name ${q(n)}\n    Override True\n    Features\n    ${f}\n}\n`); }
  put('meta.tyd', `Name ${q(pack)}\nDescription ${q(def.description)}\nAuthor "TommasoRibaudo"\nVersion ${rules.version}\n`);
  if (def.thumbnail) put('Thumbnail.png', fs.readFileSync(path.join(ROOT, def.thumbnail)));   // the game uploads it as the Workshop picture
  put('built-from.txt', `Built by tools/generate.mjs. Do not edit.\n${def.needs.map(k => `${k} ${rules.upstream[k]} version ${versions[k]}`).join('\n')}\n`);
  console.log(`${pack}: ${touched.size} overrides (${[...touched.keys()].join(', ')}); copies: ${[...copies].join(', ') || 'none'}`);
}
const bad = checkPacks();
if (bad.length) { console.error('Not installed, the game would refuse this:\n' + bad.join('\n')); process.exit(1); }
if (process.argv.includes('--install')) for (const pack of Object.keys(rules.packs)) { const to = path.join(rules.game, 'Mods', pack); fs.rmSync(to, { recursive: true, force: true }); fs.cpSync(path.join(ROOT, 'dist', pack), to, { recursive: true }); }
v.warn.forEach(w => console.log('warning:', w));
