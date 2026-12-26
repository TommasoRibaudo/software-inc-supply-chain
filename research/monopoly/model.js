// A simple market: you, one rival, and maybe a challenger, month by month. Not the game: a sketch to try rules on.
// From the game: price curve, price limit, quality curve, ageing, recognition weights. Marked GUESS: everything in G.
// 100 money = one month of the whole market at the fair price.
const F = [.1,.14,.18,.24,.31,.42,.6,.8,.92,1.05,1.12,1.18,1.21,1.23,1.24,1.23,1.21,1.18,1.12,1.05,1,.9,.8,.65,.5,.38,.27,.2,.16,.12,.1,.09,.08,.07,.06,.05,.04,.03,.02,.01,0];
const G = {
  base: 0.10, phone: 0.15, apps: 0.45, ownApps: 0.10, most: 0.75, // what makes people stuck (hold)
  room: 1.5,        // stuck buyers all leave at 1 + room x hold
  wait: 0.6,        // stuck people who refuse the price: this part keeps the old version, the rest is gone
  without: 0.05,    // how attractive buying nothing is, next to a good product at a fair price
  quit: 0.025,      // subscribers who are not stuck and leave per month at 2x the price
  sour: 0.005,      // recognition lost per month at 2x the price, by share of users
  learn: 0.012,     // recognition won per month by selling a good product
  lure: 28,         // months of full monopoly at 1x too much before a challenger comes
  legal: 24, big: 0.7, damages: 0.3, opened: 24 // lawsuit: months, share, part of the overcharge, months of open format
};
const clamp = (x, a, b) => Math.min(b, Math.max(a, x));
function appeal(r) { const x = clamp(r, 0, 2) * 20, i = Math.min(39, Math.floor(x)); return F[i] + (F[i + 1] - F[i]) * (x - i); }
const limit = r => r <= 1.75 ? 1 : Math.max(0, (2 - r) / .25);
const taste = q => clamp(Math.pow(q, 1.75) * (3 - 2 * q), 0, 1);

function run(o, g) {
  o = Object.assign({ rules: true, years: 30, early: 1, late: 1, squeezeYear: 10, stopYear: 99, phone: false, apps: false, ownApps: 0,
    improve: true, rival: true, lawyers: 0, settle: false, rivalPrice: 1, retention: 72, subYear: 99, intro: false, better: 99 }, o);
  g = Object.assign({}, G, g);
  const life = o.retention, stay = Math.pow(.01, 1 / life);
  const P = [
    { name: 'you', q: .8, rec: .3, users: 0, born: 0, on: true },
    { name: 'rival', q: .72, rec: .3, users: 0, born: 24, on: o.rival },
    { name: 'challenger', q: .85, rec: .15, users: 0, born: 0, on: false }];
  let paying = 0, young = []; let total = 0, over = 0, tension = 0, suitEnd = -1, suitNeed = 0, open = -1, claim = 0; const log = [], events = [];
  const pool = 1 / (1 - stay); // users in the market once it has settled, in months of sales
  for (let m = 0; m < o.years * 12; m++) {
    const y = m / 12, price = y >= o.squeezeYear && y < o.stopYear ? o.late : o.early;
    if (y === o.better) { P[1].q = .95; P[1].born = m; events.push([y, 'The rival brings out something better']); }
    const all = P[0].users + P[1].users + P[2].users, share = all ? P[0].users / all : 0, full = clamp(all / pool, 0, 1);
    // Everyone brings out a new version every four years. Coasting: yours never comes
    P.forEach((p, i) => { if (p.on && m - p.born >= 48 && (i || o.improve || y < o.squeezeYear)) p.born = m; });
    // Hold comes from what surrounds the product. Apps follow the users, and stay away above 2x the fair price
    const sub = y >= o.subYear, paid = P[0].users ? paying / P[0].users : 0;
    const forNew = sub && o.intro ? Math.min(1, price) : price; // new subscribers get the fair price for a year
    let hold = o.rules ? g.base + (o.phone ? g.phone : 0) + (o.apps && price < 2 ? g.apps * share : 0) + g.ownApps * o.ownApps : 0;
    hold = Math.min(g.most, hold) * (m < open ? .5 : 1);
    const pull = P.map((p, i) => {
      if (!p.on) return 0;
      const age = Math.pow(.05, (m - p.born) / (life * p.q)), r = i ? (i === 2 ? .8 : o.rivalPrice) : forNew;
      const boost = 1 + (!i && o.apps ? .5 * share : 0); // game: good apps make a system sell better
      return taste(p.q) * appeal(r) * (.002 + .04 * p.rec) * age * boost * (!i && sub && m < o.subYear * 12 + 48 ? .75 : 1);
    });
    const none = o.rules ? g.without * taste(.8) * (.002 + .04 * .6) : 0;
    const sum = pull[0] + pull[1] + pull[2] + none;
    const mine = full * share * hold, stuck = mine * (1 - paid), free = 1 - mine; // stuck subscribers simply stay
    const patience = o.rules ? clamp(1 - Math.pow(Math.max(0, forNew - 1) / (g.room * Math.max(.05, hold)), 2), 0, 1) : 0;
    // In the game recognition also scales the sales themselves. Here half
    const sold = P.map((p, i) => free * (sum ? pull[i] / sum : 0) * (i ? 1 : limit(forNew)) * (i ? 1 : .5 + .5 * Math.min(1, p.rec / .6)));
    sold[0] += stuck * patience;
    const greed = Math.max(0, price - 1), room = 1 + g.room * hold;
    let keep = o.rules ? stay + (1 - stay) * hold : stay;
    if (o.rules) keep *= 1 - g.quit * greed * (1 - hold) - (price > room ? g.quit * (price - room) / .25 : 0); else keep *= limit(price);
    if (sub) { paying = paying * keep + sold[0]; young.push(sold[0]); if (young.length > 12) young.shift(); }
    const fresh = o.intro ? Math.min(paying, young.reduce((a, b) => a + b, 0) * .75) : 0;
    P.forEach((p, i) => { p.users = i ? p.users * stay + sold[i] : (p.users * (1 - paid)) * stay + stuck * (1 - patience) * (o.rules ? g.wait : 0) + (sub ? paying : sold[0]); if (p.on) p.rec = clamp(p.rec + g.learn * (1 - p.rec) * sold[i] * (p.q - .2) / .6 - .001 * p.rec, .02, 1); });
    const bills = sub ? 8 * (fresh * forNew + (paying - fresh) * price) : 100 * sold[0] * price;
    let income = bills - (o.improve || y < o.squeezeYear ? 8 : 0) - .4 * o.lawyers;
    if (o.rules) {
      P[0].rec = clamp(P[0].rec - g.sour * greed * share, .02, 1);
      tension += greed * share / g.lure;
      if (!P[2].on && tension >= 1) { P[2].on = true; P[2].born = m; events.push([y, 'A challenger enters']); }
      if (share > g.big && greed > .15) { over++; claim += sub ? 8 * (paying - fresh) * greed : 100 * sold[0] * greed; }
      if (over >= 36 && suitEnd < 0 && m >= open) { suitEnd = m + g.legal; suitNeed = Math.ceil(3 + 6 * greed); events.push([y, 'Lawsuit: abuse of a monopoly']); if (o.settle) { income -= claim * g.damages * .75; events.push([y, 'Settled']); suitEnd = -1; over = 0; claim = 0; } }
      if (suitEnd === m) {
        if (o.lawyers >= suitNeed) events.push([y, 'Won in court']);
        else { income -= claim * g.damages; open = m + g.opened; events.push([y, 'Lost: damages, open file format']); }
        suitEnd = -1; over = 0; claim = 0;
      }
    }
    total += income;
    log.push({ year: y, share, income, rec: P[0].rec, hold, price });
  }
  const at = yr => log[Math.min(log.length - 1, yr * 12 - 1)];
  return { total, log, events, at };
}
if (typeof module !== 'undefined') module.exports = { run, G };
