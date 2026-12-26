// Is "Raise for regulars" a real choice?  node research/monopoly/regulars.js
// One maker of a tool against rivals, with the mod's own numbers (PartChoice, CompanyPrices, CompanyNames, Hold). Income in % of one product's sales, summed.
// Left out: other tools of the product, computer parts, development fees, copycats. A rival that comes later stands for a copycat or open source.
const M = { worth: .2, focus: .9, loyal: .08, fit: .08, misjudge: .15, nameFeel: .6, top: .08, reach: .25, normal: .25, famous: .6, perCustomer: .06 }
const H0 = { feel: .1, per: .25, most: .75, anger: .5, raise: .075, others: 0, dear: 0 }
function rng(s) { return () => { s = (s + 0x6D2B79F5) | 0; let t = Math.imul(s ^ (s >>> 15), 1 | s); t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t; return ((t ^ (t >>> 14)) >>> 0) / 4294967296 } }
const clamp = x => Math.max(0, Math.min(1, x))
function match(seed, plan, o) {
  const r = rng(seed), H = { ...H0, ...o.H }, parts = 3
  const buyers = Array.from({ length: 25 }, () => ({ taste: [1 - M.focus, 1, 1 + M.focus][r() * 3 | 0], loyal: r() < 1 / 3, sense: r(), fit: [0, 1, 2].map(() => M.fit * (2 * r() - 1)), next: r() * 30 | 0, used: 0, last: -1, known: new Set() }))
  const makers = [0, 1, 2].map(i => ({ q: i ? .55 + .3 * r() : o.q || .75, there: i == 0 || (i <= o.rivals), log: [], fans: o.fans === undefined ? .3 : o.fans }))
  let income = 0, uses = 0, half = 0, mine = 0
  for (let t = 0; t < 300; t++) {
    if (o.enter && t == o.enter * 12) makers[2].there = true
    if (t % 36 == 0) makers.forEach((m, i) => { if (i || t) m.q = clamp((i ? .55 + .3 * r() : (o.q || .75) + .1 * (r() - .5))) })
    for (const m of makers) { m.log = m.log.filter(x => t - x.t < 60); const a = m.log.filter(x => x.raised).length, c = m.log.length - a
      m.name = (m.fans + (1 - m.fans) * Math.min(.5, c * M.perCustomer)) * (1 - Math.min(.5, a * M.perCustomer)) }
    const on = makers.filter(m => m.there), avg = on.reduce((s, m) => s + m.q, 0) / on.length
    for (const b of buyers) { if (b.next-- > 0) continue; b.next = 24 + r() * 12 | 0
      const cap = b.taste; let best = null
      for (const m of on) { const i = makers.indexOf(m)
        const place = on.length == 1 ? clamp(.5 + m.q / 2) : clamp(.5 + (m.q - avg) / (2 * M.reach))
        const mode = i == 0 ? plan(t / 12, { hold: buyers.reduce((s, x) => s + x.used, 0) / buyers.length, name: m.name }) : 'normal'
        const n = M.top * place * place / parts, exp = n * 1.5 + .01 / parts, cheap = n / 2
        let pay = mode == 'cheap' ? cheap : mode == 'expensive' ? exp : n
        const need = mode == 'cheap' ? 0 : mode == 'expensive' ? M.famous : M.normal, name = m.name
        if (name < M.normal) pay = Math.min(pay, cheap + (n - cheap) * name / M.normal); else if (name < M.famous) pay = Math.min(pay, n + (exp - n) * (name - M.normal) / (M.famous - M.normal))
        const hold = i == b.last || (i == 0 && H.others) ? Math.min(1, (i == b.last ? b.used : 0) + (i == 0 ? H.others : 0)) : 0
        let raise = 0; if (mode == 'raise') { raise = H.raise / parts * hold * Math.min(1, name / M.normal); pay += raise }
        const seen = m.q + (r() - r()) * M.misjudge * (1 - b.sense)
        const v = (M.worth * cap * seen + b.fit[i] + (b.loyal && b.known.has(i) ? M.loyal : 0) + H.feel * hold - M.nameFeel * Math.max(0, need - name)) / parts - pay
        if (!best || v > best.v) best = { v, i, pay, raise } }
      if (t >= 60 || 1) { uses++; if (best.i == 0) { income += best.pay * 100; mine++; if (t < 150) half += best.pay * 100 } }
      if (best.i != b.last) { b.last = best.i; b.used = 0 }
      b.used = best.raise > 0 ? b.used * H.anger : Math.min(H.most, b.used + H.per * (best.i == 0 && plan(t / 12, { hold: 0, name: 1 }) == 'expensive' ? H.dear : 1))
      b.known.add(best.i); makers[best.i].log.push({ t, raised: best.raise > 0 }) } }
  return { income, half, share: mine / uses }
}
const plans = {
  'always cheap': () => 'cheap', 'always normal': () => 'normal', 'always expensive': () => 'expensive', 'always raise': () => 'raise',
  'cheap 6 years, then raise': y => y < 6 ? 'cheap' : 'raise', 'cheap 6 years, then normal': y => y < 6 ? 'cheap' : 'normal',
  'raise when they are used to you': (() => { let on = false; return (y, s) => { if (y == 0) on = false; if (s.hold > .45) on = true; if (s.hold < .2) on = false; return on ? 'raise' : 'normal' } })() }
const cases = { 'one good rival': { rivals: 1 }, 'two rivals': { rivals: 2 }, 'alone': { rivals: 0 }, 'alone, rival in year 8': { rivals: 0, enter: 8 }, 'family of products, one rival': { rivals: 1, H: { others: .25 } }, 'unknown, one rival': { rivals: 1, fans: .05 } }
const N = +process.env.N || 100, only = process.argv[2]
for (const [label, H] of Object.entries(only ? { [only]: JSON.parse(only) } : { 'numbers in the mod': {} })) {
  console.log('\n' + label)
  for (const [c, o] of Object.entries(cases)) { console.log(c)
    let base; for (const [p, f] of [['always normal', plans['always normal']], ...Object.entries(plans).filter(x => x[0] != 'always normal')]) {
      const x = Array.from({ length: N }, (_, s) => match(s + 1, f, { ...o, H: { ...H, ...(o.H || {}) } })), m = k => x.reduce((s, y) => s + y[k], 0) / N
      const v = m('income'); base = base || v
      console.log('  ' + p.padEnd(34) + v.toFixed(0).padStart(6) + ((v / base - 1) * 100).toFixed(0).padStart(6) + '%   uses it ' + (m('share') * 100).toFixed(0) + '%') } } }
