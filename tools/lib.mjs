// Shared TyD helpers: a tolerant parser for checks, and text slicing so copies stay byte-for-byte.
import fs from 'node:fs'; import path from 'node:path'; import { fileURLToPath } from 'node:url';
export const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
export const rules = JSON.parse(fs.readFileSync(path.join(ROOT, 'rules/links.json'), 'utf8'));
export const read = f => fs.readFileSync(f, 'utf8').replace(/^\uFEFF/, '');
const skipStr = (s, i) => { for (i++; s[i] !== '"'; i++) if (s[i] === '\\') i++; return i; };
const eol = (s, i) => { while (i < s.length && s[i] !== '\n') i++; return i; };

/** Index just past the bracket that closes the one at i. */
export function close(s, i) {
  let d = 0;
  for (; i < s.length; i++) {
    const c = s[i];
    if (c === '#') { i = eol(s, i); continue; }
    if (c === '"') { i = skipStr(s, i); continue; }
    if (c === '{' || c === '[') d++;
    else if ((c === '}' || c === ']') && --d === 0) return i + 1;
  }
  throw new Error('unbalanced brackets');
}
/** Keys directly inside the bracket that opens at `open`: [{key, start, end, value}] as text ranges. */
export function entries(s, open) {
  const end = close(s, open) - 1, out = []; let i = open + 1;
  const ws = () => { for (;;) { if (/[\s;]/.test(s[i])) i++; else if (s[i] === '#') i = eol(s, i); else break; } };
  const tok = () => { const a = i; if (s[i] === '"') { i = skipStr(s, i) + 1; return s.slice(a + 1, i - 1); } while (i < end && !/[\s;{}\[\]#]/.test(s[i])) i++; return s.slice(a, i); };
  for (ws(); i < end; ws()) {
    const start = i;
    if (s[i] === '{' || s[i] === '[') { i = close(s, i); out.push({ start, end: i }); continue; }
    const key = tok(); while (/[ \t]/.test(s[i])) i++;
    let j = i; if (/[\r\n#]/.test(s[j])) { ws(); if (s[i] !== '{' && s[i] !== '[') { i = j; out.push({ key, start, end: j, value: '' }); continue; } }
    const v = i;
    if (s[i] === '{' || s[i] === '[') i = close(s, i); else { while (i < end && s[i] !== '\n' && s[i] !== ';' && s[i] !== '#') { if (s[i] === '"') i = skipStr(s, i); i++; } }
    out.push({ key, start, end: i, vStart: v, value: s.slice(v, i).trim() });
  }
  return out;
}
const unq = v => v?.replace(/^"([\s\S]*)"$/, '$1');
export const list = v => !v ? [] : v[0] === '[' ? [...v.slice(1, -1).matchAll(/"([^"]*)"|([^\s;"]+(?:[ \t]+[^\s;"]+)*)/g)].map(m => m[1] ?? m[2]) : [unq(v)];

/** Everything the rules need to know about a SoftwareType file. */
export function readType(file, mod, text = read(file)) {
  const s = text, open = s.indexOf('{', s.search(/SoftwareType/)), e = entries(s, open);
  const get = k => e.find(x => x.key?.toLowerCase() === k.toLowerCase()), num = v => v ? +v : null;
  const f = get('Features'); if (!f) return null;
  const features = s.slice(f.vStart, f.end);
  const groups = entries(features, 0).map(g => {
    const k = entries(features, g.start), v = n => k.find(x => x.key?.toLowerCase() === n.toLowerCase())?.value;
    return { start: g.start, end: g.end, name: unq(v('Name')), spec: unq(v('Spec')), optional: /true/i.test(v('Optional') ?? ''), unlock: num(v('Unlock')), deps: list(v('Dependencies')), cats: list(v('SoftwareCategories')) };
  });
  return { mod, file, text: s, name: unq(get('Name').value), override: !!get('Override'), unlock: num(unq(get('Unlock')?.value)), os: get('OSSupport')?.value ?? '', submarkets: list(get('SubmarketNames')?.value).length, features, groups,
    nameGens: [...s.matchAll(/NameGenerator\s+"?([^"\r\n]+?)"?\s*$/gm)].map(m => m[1]), scripts: [...s.matchAll(/Script_\w+\s+"([^"]+\.txt)"/g)].map(m => m[1]) };
}
/** One product type per category of a type. The game can only require a whole type, never a category of it. Everything inside stays as the expansion wrote it. */
export function splitType(t) {
  const s = t.text, open = s.indexOf('{', s.search(/SoftwareType/)), top = entries(s, open), at = k => top.find(x => x.key === k);
  const kids = (text, start) => entries(text, start), val = (k, n) => k.find(x => x.key === n)?.value;
  // [the category, or the year from which it counts] -> null when this category does not have it
  const has = (k, cat) => {
    const c = k.find(x => x.key === 'SoftwareCategories'); if (!c) return 0;
    if (c.value[0] !== '[') return unq(c.value) === cat ? 0 : null;
    for (const m of c.value.slice(1, -1).matchAll(/\[\s*"([^"]+)"\s*;\s*(\d+)\s*\]|"([^"]+)"/g)) if ((m[1] ?? m[3]) === cat) return +(m[2] ?? 0);
    return null;
  };
  // The text of one group or feature for one category: without SoftwareCategories, and unlocked no earlier than the category allows
  const one = (start, end, cat) => {
    const k = kids(s, start), from = has(k, cat); if (from === null) return '';
    const cuts = [], c = k.find(x => x.key === 'SoftwareCategories'), u = k.find(x => x.key === 'Unlock'), name = k.find(x => x.key === 'Name'), inner = k.find(x => x.key === 'Features');
    const line = x => { let a = x.start, b = x.end; while (/[ \t]/.test(s[a - 1])) a--; while (s[b] !== '\n') b++; return [a, b + 1]; };
    if (c) cuts.push([...line(c), '']);
    if (from && u && from > +u.value) cuts.push([u.vStart, u.end, String(from)]);
    if (from && !u) cuts.push([name.end, name.end, `\n${s.slice(s.lastIndexOf('\n', name.start) + 1, name.start)}Unlock ${from}`]);
    if (inner) for (const f of entries(s, inner.vStart)) { const x = one(f.start, f.end, cat); if (x) { if (x !== s.slice(f.start, f.end)) cuts.push([f.start, f.end, x]); } else { let a = f.start, b = f.end; while (/[ \t]/.test(s[a - 1])) a--; while (s[b] !== '\n') b++; cuts.push([a, b + 1, '']); } }
    let out = '', i = start; for (const [a, b, x] of cuts.sort((p, q) => p[0] - q[0])) { out += s.slice(i, a) + x; i = b; } return out + s.slice(i, end);
  };
  const cats = at('Categories'), feats = at('Features'), keep = ['Random', 'OptimalDevTime', 'SubmarketNames', 'OneClient', 'InHouse'];
  return entries(s, cats.vStart).map(c => {
    const k = kids(s, c.start), name = unq(val(k, 'Name')), groups = entries(s, feats.vStart).map(g => one(g.start, g.end, name)).filter(Boolean);
    return { name, text: `SoftwareType\n\t{\n\tName "${name}"\n\tDescription ${val(k, 'Description')}\n${keep.filter(at).map(x => `\t${x} ${at(x).value}\n`).join('')}\tNameGenerator ${val(k, 'NameGenerator')}\n\tCategories\n\t\t[\n\t\t\t${s.slice(c.start, c.end)}\n\t\t]\n\tFeatures\n\t\t[\n\t\t\t${groups.join('\n\t\t\t')}\n\t\t]\n\t}\n` };
  });
}
export function loadAll() {
  const dirs = { base: path.join(ROOT, 'research/base-game') };
  for (const [k, id] of Object.entries(rules.upstream)) dirs[k] = path.join(rules.workshop, id);
  const types = new Map(), makers = new Map(), forced = new Set(), versions = {};
  for (const [mod, d] of Object.entries(dirs)) {
    if (mod !== 'base') versions[mod] = read(path.join(d, 'meta.tyd')).match(/^\s*Version\s+(\S+)/m)?.[1] ?? '?';
    for (const f of fs.readdirSync(path.join(d, 'SoftwareTypes')).filter(f => f.endsWith('.tyd'))) { const t = readType(path.join(d, 'SoftwareTypes', f), mod); if (t) types.set(t.name, t); }
    const cd = path.join(d, 'CompanyTypes');
    for (const f of fs.readdirSync(cd).filter(f => f.endsWith('.tyd'))) {
      const s = read(path.join(cd, f)), e = entries(s, s.indexOf('{')); const spec = unq(e.find(x => x.key === 'Specialization')?.value), ty = e.find(x => x.key === 'Types'); if (!ty) continue;
      let force = null;
      for (const x of entries(s.slice(0, ty.end), ty.vStart)) { const k = entries(s, x.start), sw = unq(k.find(y => y.key === 'Software').value); (makers.get(sw) ?? makers.set(sw, []).get(sw)).push(spec); if (/true/i.test(k.find(y => y.key === 'Force')?.value ?? '')) force = sw; }
      if (force) forced.add(force);           // the game keeps only the last Force entry of a company type
    }
  }
  // What the Hardware pack does to the parts
  const parts = [], sp = rules.split, whole = sp && types.get(sp.product);
  if (whole) {
    types.delete(sp.product); makers.delete(sp.product);
    for (const p of splitType(whole)) { parts.push(p); types.set(p.name, readType(p.name + '.tyd', whole.mod, p.text)); }
    for (const m of sp.makers) { m.types.forEach(t => (makers.get(t) ?? makers.set(t, []).get(t)).push(m.name)); forced.add(m.force); }
  }
  return { types, makers, forced, versions, dirs, parts };
}
