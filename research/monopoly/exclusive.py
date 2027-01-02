"""Consumer hold and exclusive apps, outside the game. The same rules as ConsumerHold.cs, on a small market.
python exclusive.py            predictions for the situations that are also played in test matches
You own one computer system and one app. Rivals own the other systems and the next best app. 48 months, one version of everything.
From the game: monthly sales and prices in six saved worlds of 2000, how sales age, how users leave (computer system 72 months, app 24).
Guesses: everything in RULE."""
RULE = dict(Follow=0.7, Keep=0.6, MostGain=4.0, Tired=12.0, Rest=36.0)
# From control matches only (everywhere, rule off, worlds SA and SB): thousand copies a month at the start, and users in thousands
SYSTEMS = {'small': (40, 2300, [250, 80], [7500, 2600]), 'big': (110, 8000, [120, 60], [3000, 1400])}
APPS = {'strong': (7, .5), 'weak': (1.2, 4)}                           # copies a month on all systems, appeal of the best other app compared with yours
QUALITY = {'good': 1.0, 'poor': .35}                                   # how your system compares with the others, as the rule sees it


def price_curve(x):                                                     # what is left of sales at x times the fair price, calculated earlier in docs/MONOPOLY.md
    pts = [(1, 1), (1.1, .73), (1.25, .43), (1.5, .2), (1.75, .1), (2, 0)]
    for (a, u), (b, v) in zip(pts, pts[1:]):
        if x <= b: return u + (v - u) * max(0, x - a) / (b - a)
    return 0


def play(size, app, quality, exclusive, on=True, months=36, ask=1.0, R=RULE, p_sys=150, p_app=75, apps=1):
    s, mine, others, rest = SYSTEMS[size]; rest = list(rest); a, alt = APPS[app]; miss = 1 / (1 + alt); keep_s = .01 ** (1 / 72)
    owners = 0.; out = dict(system=0., app=0., units=0.); patience = 1.; peak = 0.
    for m in range(months):
        age_s, age_a = .1 ** (m / 36), .2 ** (m / 36)
        demand = a * age_a * apps; tot = mine + sum(rest); top = max([mine] + rest)
        full = demand; own = full * mine / tot
        held = 0.
        if exclusive and on:
            away = full - own; follow = R['Follow'] * miss * QUALITY[quality]; moved = away * follow; app_units = own + moved
            held = min(.9, owners * max(0, 1 - m / 60) * miss / mine) * patience   # owners of the app, forgotten after five years
        elif exclusive:                                                 # the game itself: only the biggest of your own systems counts, as if nobody else had one
            moved = 0; app_units = full * top / tot
        else: moved, app_units = 0, full
        base = s * age_s; left = price_curve(ask); left = left + (1 - left) * held if on else left
        units = min(base * left + moved * left, base * R['MostGain'])
        if on and exclusive: patience = max(0, patience - (ask - 1) / R['Tired']) if ask > 1.1 else min(1, patience + 1 / R['Rest'])
        lost = mine * (1 - keep_s); mine += units - lost * (1 - R['Keep'] * held if on else 1)
        rest = [r * keep_s + o * age_s - moved * r / sum(rest) for r, o in zip(rest, others)]
        owners = min(mine if exclusive else 1e9, owners + app_units); peak = max(peak, held)
        out['system'] += units * p_sys * ask / 1000; out['app'] += app_units * p_app / 1000; out['units'] += units
    out['total'] = out['system'] + out['app']; out['share'] = mine / (mine + sum(rest)); out['held'] = peak
    return out


if __name__ == '__main__':
    print('Exclusive against everywhere, 36 months. Rule off = the game as it is\n%-7s %-7s %-6s %28s %28s' % ('system', 'app', 'fit', 'rule on: system / app / $M', 'rule off: system / app / $M'))
    for size in SYSTEMS:
        for app in APPS:
            for q in QUALITY:
                r = []
                for on in (True, False):
                    e, w = play(size, app, q, True, on), play(size, app, q, False, on)
                    r.append('%+5.0f%% / %+4.0f%% / %+6.0f' % (100 * (e['system'] / w['system'] - 1), 100 * (e['app'] / w['app'] - 1), e['total'] - w['total']))
                print('%-7s %-7s %-6s %28s %28s' % (size, app, q, r[0], r[1]))
    print('\nSqueeze: strong app, small good system, price of the system against fair price (income in $M)')
    for n in (1, 3):
        print('  %d exclusive app(s): ' % n + '  '.join('%.2fx %.0f' % (x, play('small', 'strong', 'good', True, ask=x, apps=n)['total']) for x in (1, 1.1, 1.25, 1.5, 1.75)) + '   most users held %.0f%%' % (100 * play('small', 'strong', 'good', True, apps=n)['held']))
    print('  dearer system, one strong app, system $400: exclusive %+.0f' % (play('small', 'strong', 'good', True, p_sys=400)['total'] - play('small', 'strong', 'good', False, p_sys=400)['total']))
    print('Each guess halved and doubled, small good system, strong app: exclusive minus everywhere, $M')
    for k in RULE:
        print('  %-9s' % k + '  '.join('%.1fx %+.0f' % (f, play('small', 'strong', 'good', True, R=dict(RULE, **{k: RULE[k] * f}))['total'] - play('small', 'strong', 'good', False)['total']) for f in (.5, 1, 2)))
