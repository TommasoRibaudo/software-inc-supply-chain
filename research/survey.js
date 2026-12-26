// Tolerant TyD reader: enough to summarise SoftwareType files.
const fs = require('fs'), path = require('path');
function tokenize(s) {
  const t = []; let i = 0;
  while (i < s.length) {
    const c = s[i];
    if (c === '#') { while (i < s.length && s[i] !== '\n') i++; continue; }
    if (c === '\n' || c === ';') { t.push({ k: 'sep' }); i++; continue; }
    if (/\s/.test(c)) { i++; continue; }
    if ('{}[]'.includes(c)) { t.push({ k: c }); i++; continue; }
    if (c === '"') { let j = i + 1, v = ''; while (j < s.length && s[j] !== '"') { if (s[j] === '\\') j++; v += s[j]; j++; } t.push({ k: 'str', v }); i = j + 1; continue; }
    let j = i, v = ''; while (j < s.length && !/[\s;{}\[\]#]/.test(s[j])) { v += s[j]; j++; } t.push({ k: 'str', v }); i = j;
  }
  return t;
}
function parse(tokens) {
  let p = 0;
  const skip = () => { while (p < tokens.length && tokens[p].k === 'sep') p++; };
  function value() {
    skip(); const t = tokens[p];
    if (!t) return null;
    if (t.k === '{') { p++; return table(); }
    if (t.k === '[') { p++; return list(); }
    if (t.k === 'str') { p++; return t.v; }
    return null;
  }
  function table() {
    const o = {};
    for (;;) {
      skip(); const t = tokens[p];
      if (!t || t.k === '}') { p++; return o; }
      if (t.k !== 'str') { p++; continue; }
      const key = t.v; p++;
      // value on same line (a sep right after the key means "no inline value" unless next is { or [)
      let q = p; while (q < tokens.length && tokens[q].k === 'sep') q++;
      const nx = tokens[q];
      if (tokens[p] && tokens[p].k === 'sep' && !(nx && (nx.k === '{' || nx.k === '['))) { o[key] = true; continue; }
      const v = value();
      if (key in o) { if (!Array.isArray(o['__multi_' + key])) o['__multi_' + key] = [o[key]]; o['__multi_' + key].push(v); } else o[key] = v;
    }
  }
  function list() {
    const a = [];
    for (;;) { skip(); const t = tokens[p]; if (!t || t.k === ']') { p++; return a; } a.push(value()); }
  }
  skip(); const root = tokens[p]; p++;       // "SoftwareType"
  skip(); if (tokens[p] && tokens[p].k === '{') { p++; return table(); }
  return {};
}
const arr = v => v == null ? [] : Array.isArray(v) ? v : [v];
const out = [];
for (const dir of process.argv.slice(2)) {
  for (const f of fs.readdirSync(dir).filter(f => f.endsWith('.tyd'))) {
    const t = parse(tokenize(fs.readFileSync(path.join(dir, f), 'utf8')));
    const cats = arr(t.Categories).map(c => ({ name: c.Name, unlock: +c.Unlock || null, hardware: c.Hardware === 'True', pop: +c.Popularity }));
    const specs = arr(t.Features).map(sf => {
      const subs = arr(sf.Features);
      const unl = subs.map(s => +s.Unlock || 0);
      return {
        name: sf.Name, spec: sf.Spec, optional: sf.Optional === 'True', deps: arr(sf.Dependencies),
        cats: arr(sf.SoftwareCategories), devTime: +sf.DevTime, unlock: +sf.Unlock || null,
        subs: subs.map(s => ({ name: s.Name, unlock: +s.Unlock || null, level: +s.Level, cats: arr(s.SoftwareCategories), server: s.Server ? +s.Server : undefined, desc: s.Description })),
        firstSubUnlock: unl.length ? Math.min(...unl) : null,
      };
    });
    out.push({
      mod: path.basename(path.dirname(dir)), file: f, name: t.Name, override: t.Override || null, unlock: +t.Unlock || null,
      os: arr(t.OSSupport), inHouse: t.InHouse === 'True', oneClient: t.OneClient === 'True', hardwareType: t.Hardware === 'True',
      submarkets: arr(t.SubmarketNames), cats, specs,
      addons: arr(t.AddOns).map(a => ({ name: a.Name, unlock: +a.Unlock || null })),
    });
  }
}
fs.writeFileSync(process.env.OUT, JSON.stringify(out, null, 1));
for (const t of out) {
  console.log(`\n## ${t.name}  [${t.mod}] unlock ${t.unlock} os=${t.os.join('/') || '-'} inHouse=${t.inHouse}${t.override ? ' OVERRIDE=' + t.override : ''}`);
  console.log(`   cats: ${t.cats.map(c => `${c.name}(${c.unlock}${c.hardware ? ',HW' : ''})`).join(' | ')}`);
  for (const s of t.specs) console.log(`   - [${s.spec}] ${s.name}${s.optional ? ' (optional)' : ''}${s.cats.length ? ' cats=' + s.cats.join(',') : ''} subs=${s.subs.length}${s.deps.length ? '  DEPENDS: ' + s.deps.join(', ') : ''}`);
}
