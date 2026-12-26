// An AI company owns the 2D Editor your games need. 100 = the sales of one normal game. Run: node owner.js
// Counted in saved matches: an editor earns about what a game does, about 15 products a year need one, a game needs 3 tools.
// From the game's files: making an editor takes 35/40 of a game. From our mod: what tools cost, what quality is worth, how companies differ, and what older technology costs. GUESS: everything in H.
const H = {
  leave: 0.06,    // leaving a tool you have used for years costs this share of the next product's sales
  years: 4,       // how fast that grows
  step: 0.02,     // the owner raises its price by at most this much a year
  most: 0.15,     // and never above this share of sales
  fresh: 0.08,    // part of the companies replaced by new ones every year, who are not used to any tool
  lure: 0.3,      // overcharge x years x share of buyers before a challenger comes
  house: 0.5,     // a tool only for yourself takes this part of the work, a new version half of that
  start: 0.5, later: 0.85, // sales of your editor to the public, first version and later ones, next to a normal one
  wages: 0.15, court: 2, refund: 0.5, watched: 8 // lawyers' yearly cost each (about $0.1M, with a game at $73M), years in court, part of the overcharge you get back, years of fair prices after a win
};
const W = 0.2, TOOLS = 3, OLD = 0.1 * 2 / 3, LIKE = 0.08 / 3, // the mod: quality, two years behind, liking or loyalty for a maker
  MAKE = 35 / 40 * 100;
const place = (q, all) => Math.min(1, Math.max(0, all.length === 1 ? .5 + q / 2 : .5 + (q - all.reduce((a, b) => a + b, 0) / all.length) / .5));
const usual = (q, all) => .08 * place(q, all) ** 2 / TOOLS; // the mod's Normal price for a tool
function random(seed) { return () => { seed = (seed * 1664525 + 1013904223) >>> 0; return seed / 4294967296; }; }

function world(o, g) {
  o = Object.assign({ seed: 1, rule: 'hold', rival: 0, games: 1, plan: 'pay', act: 9, years: 25, lawyers: 5, sell: .01, patient: 0 }, o); g = Object.assign({}, H, g);
  const r = random(o.seed * 7919 + 17); for (let i = 0; i < 5; i++) r();
  const bell = () => Math.sqrt(-2 * Math.log(r() + 1e-9)) * Math.cos(6.2832 * r());
  const firm = first => ({ size: 100 * Math.exp(1.1 * bell() - .3), taste: [.1, 1, 1.9][Math.floor(r() * 3)], likes: { owner: 2 * r() - 1, other: 2 * r() - 1, challenger: 2 * r() - 1, mine: 2 * r() - 1 }, loyal: r() < 1 / 3, with: first ? 'owner' : '', used: 0 });
  const firms = Array.from({ length: 15 }, () => firm(true));
  const me = { size: 100 * o.games, taste: 1, with: 'owner', used: 0, me: true }, everyone = [...firms, me];
  const Q = { owner: .8, other: o.rival ? .8 - o.rival : .7 };
  let price = 0, tension = 0, over = 0, paidOver = 0, suit = -1, calm = -1, money = 0, earned = 0, built = -1; const log = [], events = [];
  const cost = (f, tool, p) => p - W * f.taste * Q[tool] / TOOLS + (tool === 'other' && !o.rival ? OLD : 0) - (f.me ? 0 : LIKE * (f.likes[tool] + (f.loyal && f.with === tool ? 1 : 0))) + (f.with && f.with !== tool ? g.leave * (1 - Math.exp(-f.used / g.years)) : 0);
  for (let y = 0; y < o.years; y++) {
    // Your own editor: ready a year after you decide, a new version every four years
    let mine = 0;
    if ((o.plan === 'house' || o.plan === 'sell') && y >= o.act - 1) {
      const n = y - (o.act - 1), public_ = o.plan === 'sell';
      mine -= n ? MAKE * (public_ ? 1 : g.house / 2) / 4 : MAKE * (public_ ? 1 : g.house); // later versions are paid for bit by bit
      if (n >= 1) { if (built < 0) { built = y; events.push([y, public_ ? 'Your editor goes on sale' : 'Your own editor is ready']); } Q.mine = [.65, .74, .8][Math.min(2, Math.floor((n - 1) / 4))]; if (public_) mine += 100 * (n <= 4 ? g.start : g.later) / 4; }
    }
    const all = [Q.owner, ...(o.rival || Q.challenger ? [Q.challenger || Q.other] : []), ...(o.plan === 'sell' && Q.mine ? [Q.mine] : [])];
    const fair = usual(Q.owner, all), P = { other: o.rival ? usual(Q.other, all) : 0, challenger: .003, mine: o.sell };
    const choices = f => ['owner', 'other', ...(Q.challenger ? ['challenger'] : []), ...(Q.mine && (f.me || o.plan === 'sell') ? ['mine'] : [])];
    const pick = (f, p) => { let b, v = 1e9; for (const t of choices(f)) { const c = cost(f, t, t === 'owner' ? p : t === 'mine' && f.me ? 0 : P[t]); if (c < v - 1e-9) { v = c; b = t; } } return b; };
    // The owner asks what earns most this year, if it knows its customers. In our mod it can only choose between three prices
    let tries = o.rule === 'fair' || y < calm ? [fair] : o.rule === 'mod' ? [fair * .5, fair, fair * 1.5 + .01 / TOOLS] : [];
    if (o.rule === 'hold' && y >= calm) for (let p = Math.max(.001, price - .04); p <= Math.min(g.most, Math.max(price, fair) + g.step); p += .0025) tries.push(p);
    let best = -1; const from = price; price = tries[0]; for (const p of tries) { const e = everyone.reduce((s, f) => s + (pick(f, p) === 'owner' ? f.size * (p + o.patient * fair) : 0), 0); if (e > best) { best = e; price = p; } }
    // Everyone starts new products
    for (let i = 0; i < firms.length; i++) if (r() < g.fresh) { const size = firms[i].size; firms[i] = firm(false); firms[i].size = size; }
    let ours = 0, users = 0, theirs = 0;
    for (const f of firms) { const t = pick(f, price); f.used = t === f.with ? f.used + 1 : 1; f.with = t; if (t === 'owner') { users++; theirs += f.size * price; } if (t === 'mine') ours += f.size * P.mine; }
    let t = o.plan === 'pay' || o.plan === 'sue' || y < o.act ? 'owner' : o.plan === 'smart' ? pick(me, price) : o.plan === 'switch' ? (Q.challenger ? 'challenger' : 'other') : 'mine';
    const move = t !== me.with ? g.leave * (1 - Math.exp(-me.used / g.years)) : 0; me.used = t === me.with ? me.used + 1 : 1; me.with = t;
    const toll = t === 'mine' ? 0 : t === 'owner' ? price : P[t];
    let year = me.size * (1 - toll - move - (t === 'other' && !o.rival ? OLD : 0) + .15 * 1.5 * (Q[t] - Q.owner) / TOOLS) + mine + ours; // mod: tools change your quality by 0.15 x the difference
    const share = users / firms.length, extra = Math.max(0, price - fair);
    tension += extra * share; if (!Q.challenger && !o.rival && o.rule === 'hold' && tension > g.lure) { Q.challenger = .72; events.push([y, 'A challenger enters']); }
    if (o.plan === 'sue' && y >= o.act - 1) year -= g.wages * o.lawyers;
    if (extra > .01 && share > .7) { over++; } if (t === 'owner') paidOver += extra * me.size;
    if (o.plan === 'sue' && y >= o.act && suit < 0 && over >= 3 && y >= calm) { suit = y + g.court; events.push([y, 'You sue the owner']); }
    if (suit === y) { suit = -1; over = 0; if (o.lawyers >= 4) { year += paidOver * g.refund; paidOver = 0; calm = y + 1 + g.watched; events.push([y, 'You win: fair prices']); } else events.push([y, 'You lose']); }
    if (t === 'owner') theirs += me.size * price; earned += theirs; money += year; log.push({ price, share, year, toll });
  }
  return { money, earned, log, events };
}
const average = (o, g, n = 40) => { let m = 0, e = 0; const c = [], happened = {}; const p = [], s = []; for (let i = 1; i <= n; i++) { const w = world({ ...o, seed: i }, g); m += w.money / n; e += w.earned / n; for (const [y, t] of w.events) (happened[t] = happened[t] || []).push(y); let sum = 0; w.log.forEach((l, y) => { sum += l.year; c[y] = (c[y] || 0) + sum / n; p[y] = (p[y] || 0) + l.price / n; s[y] = (s[y] || 0) + l.share / n; }); } return { money: m, earned: e, p, s, c, happened }; };
if (typeof module !== 'undefined') module.exports = { world, average, H };
if (typeof require !== 'undefined' && require.main === module) {
  // node owner.js prices | plans | guesses | patience. Without a word: all of them
  const want = process.argv[2], at = [0, 4, 8, 12, 16, 24], markets = { 'sole seller': 0, 'worse rival': .15, 'equal rival': .0001 }, plans = ['pay', 'switch', 'house', 'sell', 'sue'];
  const next = (o, g, n) => Math.round(average(o, g, n).money - average({ rule: 'fair', rival: o.rival, games: o.games }, g, n).money);
  if (!want || want === 'prices') { console.log('what the owner asks, % of your sales, year', at.map(y => String(y + 1).padStart(5)).join(''), '| its buyers %');
    for (const [m, rival] of Object.entries(markets)) for (const rule of ['fair', 'mod', 'hold']) { const a = average({ rule, rival }); console.log((m + ', ' + rule).padEnd(42), at.map(y => (100 * a.p[y]).toFixed(1).padStart(5)).join(''), '|', at.map(y => String(Math.round(100 * a.s[y])).padStart(4)).join('')); } }
  if (!want || want === 'plans') { console.log('money over 25 years next to always paying a fair price (100 = one game). Acting in year 3 / 6 / 9 / 15');
    for (const [m, rival] of Object.entries(markets)) for (const games of [.5, 1, 3]) for (const rule of ['fair', 'mod', 'hold']) console.log((m + ', ' + games + ' a year, ' + rule).padEnd(34), plans.map(p => (p + ' ' + (p === 'pay' ? [8] : [2, 5, 8, 14]).map(act => next({ rule, rival, games, plan: p, act })).join('/')).padEnd(p === 'pay' ? 10 : 29)).join('')); }
  if (!want || want === 'guesses') { console.log('best two plans when every guess is halved and doubled, sole seller, acting in year 6, for 0.5 / 1 / 3 games a year');
    for (const k of ['', ...Object.keys(H)]) for (const x of k ? [.5, 2] : [1]) { const g = k ? { [k]: H[k] * x } : {}; console.log((k + ' x' + x).padEnd(12), [.5, 1, 3].map(games => plans.map(plan => [next({ plan, games, act: 5 }, g, 25), plan]).sort((a, b) => b[0] - a[0]).slice(0, 2).map(([m, p]) => p + ' ' + m).join(' > ').padEnd(28)).join('')); } }
  if (!want || want === 'patience') { console.log('does the owner gain by thinking ahead?');
    for (const [m, rival] of Object.entries(markets)) for (const patient of [0, 2, 5, 10]) { const a = average({ rival, patient, games: 1 }); console.log((m + ', patience ' + patient).padEnd(28), 'owner earns', Math.round(a.earned), '| you', next({ rival, patient, games: 1 }), '| price year 25', (100 * a.p[24]).toFixed(1) + '%', '| buyers left', Math.round(100 * a.s[24]) + '%'); } }
}
