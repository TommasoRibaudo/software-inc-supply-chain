// Run: node situations.js
const { run, G } = require('./model.js');
const eco = { phone: true, apps: true, ownApps: 1 };
const sub = { subYear: 10, intro: true, squeezeYear: 12 };
const S = {
  'TODAY fair price': { rules: false },
  'TODAY 1.5x from yr 12': { rules: false, late: 1.5, squeezeYear: 12 },
  'TODAY alone, 1.75x': { rules: false, rival: false, early: 1.75, late: 1.75 },
  'TODAY better rival yr 15': { rules: false, better: 15 },
  'NEW   better rival yr 15, one product': { better: 15 },
  'NEW   better rival yr 15, ecosystem': { ...eco, better: 15 },
  'NEW   one-off, 1.5x, ecosystem': { ...eco, late: 1.5, squeezeYear: 12 },
  'NEW   alone, 1.75x, one product': { rival: false, early: 1.75, late: 1.75 },
  'NEW   subscr., fair, one product': { ...sub },
  'NEW   subscr. 1.5x, one product': { ...sub, late: 1.5 },
  'NEW   subscr., fair, ecosystem': { ...eco, ...sub },
  'NEW   subscr. 1.25x, ecosystem': { ...eco, ...sub, late: 1.25 },
  'NEW   subscr. 1.5x, ecosystem': { ...eco, ...sub, late: 1.5 },
  '      same, 6 lawyers': { ...eco, ...sub, late: 1.5, lawyers: 6 },
  '      same, settle': { ...eco, ...sub, late: 1.5, settle: true },
  '      same, everyone pays it': { ...eco, ...sub, late: 1.5, intro: false },
  '      same, and coast': { ...eco, ...sub, late: 1.5, improve: false },
  '      same, better rival yr 15': { ...eco, ...sub, late: 1.5, better: 15 },
  'NEW   subscr. 2x, ecosystem': { ...eco, ...sub, late: 2 },
};
const f = (x, n = 5) => String(Math.round(x)).padStart(n);
const mean = (r, a, b, k) => { const l = r.log.slice(a * 12, b * 12); return l.reduce((s, x) => s + x[k], 0) / l.length; };
const spans = [[6, 10], [10, 14], [16, 20], [26, 30]];
console.log('averages over years 6-10, 10-14, 16-20, 26-30'); console.log('situation'.padEnd(38), 'total | income a month      | users %            | recognition %');
for (const [n, o] of Object.entries(S)) {
  const r = run(o);
  console.log(n.padEnd(38), f(r.total, 6), '|', spans.map(s => f(mean(r, ...s, 'income'))).join(''), '|', spans.map(s => f(100 * mean(r, ...s, 'share'))).join(''), '|', spans.map(s => f(100 * mean(r, ...s, 'rec'))).join(''), '|', r.events.map(e => Math.round(e[0]) + ' ' + e[1]).join('; '));
}
// Best price from year 10, for every ecosystem size, and how the guesses change it
let L = 0;
const best = (o, g) => { o = { ...o, ...sub, squeezeYear: 12 }; return best1(o, g); };
const best1 = (o, g) => { let b = [0, -1e9]; for (let p = .8; p <= 2.2; p += .05) { const t = run({ ...o, late: p, lawyers: L }, g).total; if (t > b[1]) b = [p, t]; } return b[0].toFixed(2) + 'x (' + Math.round(100 * (b[1] / run({ ...o, late: 1 }, g).total - 1)) + '%)'; };
const E = { none: {}, phone: { phone: true }, apps: { apps: true }, all: eco };
console.log('\nsubscription from year 10: best price for existing customers from year 12 (extra income over the fair price)');
const tries = { normal: {}, ...Object.fromEntries(['room', 'wait', 'without', 'quit', 'sour', 'lure', 'damages', 'opened', 'apps'].flatMap(k => [[k + ' x0.5', { [k]: G[k] / 2 }], [k + ' x1.5', { [k]: G[k] * 1.5 }]])) };
console.log(''.padEnd(16), Object.keys(E).map(x => x.padEnd(14)).join(''));
for (L of [0, 9]) for (const [n, g] of L ? [['with 9 lawyers', {}]] : Object.entries(tries)) console.log(n.padEnd(16), Object.values(E).map(o => best(o, g).padEnd(14)).join(''));
console.log('\nsubscription, squeeze from year 12 for N years, whole ecosystem: extra income over fair');
const own = { ...eco, ...sub, squeezeYear: 12 };
for (const p of [1.25, 1.5, 1.75, 2]) console.log(p + 'x', [2, 4, 6, 9, 12, 18].map(n => n + 'y ' + Math.round(100 * (run({ ...own, late: p, stopYear: 12 + n }).total / run(own).total - 1)) + '%').join('  '), '| 9 lawyers', [6, 18].map(n => n + 'y ' + Math.round(100 * (run({ ...own, late: p, stopYear: 12 + n, lawyers: 9 }).total / run(own).total - 1)) + '%').join('  '));
