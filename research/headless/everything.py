"""One test that plays every scripted scenario once with the current code, and says which ones went wrong.

  python everything.py WORK OUT [--only name ...] [--first N]

Run `python run.py WORK OUT --accept` first, as for any other run. One game copy plays the scenarios one after another
at low priority, so the computer stays usable. It takes about half an hour. Every match is kept in the archive.

A scenario passes when the game played it to the end, the log has no error of the mod, and the lines it should write are there.
It does not look at the screen: what a window looks like still needs a person.
"""
import argparse, os, re, subprocess, sys, time
HERE = os.path.dirname(os.path.abspath(__file__))
S = lambda n: os.path.join(HERE, 'starts', 'SCTEST %s.sav' % n)
ED = ['--own', '2D Editor:best:0.8']
# name, what it covers, run.py options, lines the log must have, checking scripts to run on the result
SCENARIOS = [
    ('plain', 'ten years with an idle player: payments and cost figures', ['--start', S('SA 2000'), '--days', '120'], ['RUNNER played', r'work per day [\d.]+ ms'], ['payments', 'costs']),
    ('forty-years', 'a long save: the time the mod takes per day', ['--start', S('SA 2000'), '--days', '480', '--limit', '900'], [r'work per day [\d.]+ ms'], ['payments']),
    ('new-game', 'a new game, with the years the game simulates before it', ['--start', 'NEW:2000', '--days', '24', '--limit', '600'], ['RUNNER new game ready', 'before the start \\d+ months'], []),
    ('toggle', 'switching the mod off and on, and saving in between', ['--start', S('SA 2000'), '--days', '12', '--make', 'toggle'], ['RUNNER toggle on again', 'RUNNER toggle saving'], []),
    ('broken', 'a save whose mod data is damaged in four places still loads, and the mod stays on', ['--start', S('SB 2000'), '--days', '6', '--make', 'broken'], [r'RUNNER broken: links \d+ before', 'RUNNER toggle after a damaged save', 'damaged numbers in "'], []),
    ('news', 'newspaper stories, and the Supply chain windows of a company and a product', ['--start', S('SB 2000'), '--days', '60', '--limit', '420', '--make', 'news'], ['news printed [1-9]'], []),
    ('built', 'an own product and a subsidiary\'s product built from bought tools, saved and loaded', ['--start', S('SB 2000'), '--days', '2', '--make', 'make:best:2D Editor'], ['RUNNER (own|part)'], ['costs']),
    ('computer', 'a computer built from bought parts', ['--start', S('SC 2000'), '--days', '2', '--make', 'make:best:Desktop Computer'], ['RUNNER (own|part)'], ['costs']),
    ('rent', 'a subscription: what stores and tools take in eight months', ['--start', S('SA 2000'), '--days', '2', '--make', 'make:best:Game:rent'], ['RUNNER (own|part)'], []),
    ('design', 'the design window with its cost table, sold and as a subscription', ['--start', S('SA 2000'), '--days', '2', '--make', 'design:Game', '--set', 'CourtPay=1'], ['RUNNER (look|own|design)'], []),
    ('leader', 'project management: the leader\'s rules, tools and systems', ['--start', S('SB 2000'), '--days', '3', '--own', 'Operating System:best:1', '--make', 'auto:Database Software'], ['RUNNER auto'], []),
    ('price', 'the Price for companies window, every text', ['--start', S('SA 2000'), '--days', '2', '--own', 'Database Software/Database Server:q0.4n0.8:0.56', '--make', 'price'], ['RUNNER price fits', 'RUNNER all done'], []),
    ('publish', 'a publisher deal with free use', ['--start', S('GE1S 1990'), '--days', '24'] + ED + ['--make', 'publish:free'], ['RUNNER publish'], ['costs']),
    ('exclusive', 'an app that only runs on the player\'s own system', ['--start', S('SA 2000'), '--days', '12', '--make', 'exclusive:big:strong:good:only:1'], ['exclusive apps'], []),
    ('court', 'the only seller at Extortion, sued, settles with the real button', ['--start', S('SA 2000'), '--days', '72', '--limit', '420', '--own', '2D Editor:best:1:24:sole', '--make', 'court:settle', '--set', 'Price=4'], ['player sued \\d+'], []),
    ('store', 'the player designs, builds and runs a distribution platform', ['--start', S('SA 2000'), '--days', '6'] + ED + ['--make', 'store'], ['platforms need'], []),
    ('takeover', 'the player takes over a platform with servers that are too small', ['--start', S('SA 2000'), '--days', '6', '--make', 'takeover:0.4'], ['RUNNER takeover'], []),
    ('servers', 'customers and products built on yours use your servers', ['--start', S('SD 2000'), '--days', '12', '--own', 'Groupware:online:1', '--set', 'NetBought=1'], ['RUNNER online'], []),
    ('orders', 'orders for the player\'s computer parts, accepted and delivered', ['--start', 'NEW:2000', '--days', '60', '--limit', '600', '--own', 'Processor:best:1:12', '--packs', 'Software Expansion,Gaming Expansion,Hardware Expansion,Supply Chain Hardware', '--data', os.path.join(HERE, '..', '..', 'dist'), '--set', 'Orders=1', 'Price=1'], ['part orders [1-9]'], ['orders']),
    ('subsidiaries', 'four subsidiaries told to use only our parts', ['--start', S('SF 2000'), '--days', '24', '--make', 'subs:best:4', '--set', 'Supply=2'], ['own parts by policy'], []),
    ('move', 'moving the company to another plot', ['--start', S('SA 2000'), '--days', '12'] + ED + ['--make', 'move'], ['RUNNER moving'], []),
]
# Lines with these words are the game's own and were there before the mod
KNOWN = ('Error applying mod with error',)


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument('work'); p.add_argument('out'); p.add_argument('--only', nargs='+'); p.add_argument('--first', type=int, default=0)
    a = p.parse_args(); results = []
    for k, (name, about, options, wanted, checks) in enumerate(SCENARIOS):
        if a.only and name not in a.only: continue
        # Whether a company orders the player's part is luck, so that one may be played up to three times
        for attempt in range(3 if name == 'orders' else 1):
            out = os.path.join(a.out, name); t0 = time.time()
            log = os.path.join(a.work, 'i%d' % a.first, 'log.txt')
            if os.path.exists(log): os.remove(log)                  # so a run that never started does not show the log of the one before
            r = subprocess.run([sys.executable, os.path.join(HERE, 'run.py'), a.work, out, '--mod', 'on', '--parallel', '1', '--first', str(a.first), '--seeds', str(900 + k + 40 * attempt),
                                '--note', 'everything.py: ' + about] + options, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, errors='replace', cwd=HERE)
            text = open(log, encoding='utf8', errors='replace').read() if os.path.exists(log) else ''
            wrong = [l.strip()[:160] for l in r.stdout.split('\n') if 'PROBLEM' in l or 'Run --accept' in l or 'Traceback' in l]
            if name == 'price': wrong = [w for w in wrong if 'could not be read' not in w]      # this one only measures texts and saves no match
            wrong += ['log: ' + l.strip()[:160] for l in text.split('\n') if ('Exception' in l or 'load errors' in l or 'stopped before the start' in l) and not any(w in l for w in KNOWN)]
            wrong += ['log: ' + l.strip()[:160] for l in text.split('\n') if 'could not read' in l or (name != 'broken' and 'damaged numbers' in l)]
            wrong += ['missing in the log: ' + w for w in wanted if not re.search(w, text)]
            wrong += ['log: ' + l.strip()[:160] for l in text.split('\n') if 'RUNNER price TOO LONG' in l]
            for c in checks:
                args = [out] + ([options[1].replace('.sav', '.json').replace('SCTEST ', '').replace(' ', '-')] if c == 'payments' else [])
                x = subprocess.run([sys.executable, os.path.join(HERE, c + '.py')] + args, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, errors='replace', cwd=HERE).stdout.strip()
                open(os.path.join(out, c + '.txt'), 'w', encoding='utf8').write(x)
                if 'Traceback' in x or re.search(r'\b[1-9]\d* (wrong|bad)\b', x): wrong.append('%s.py: %s' % (c, x.split('\n')[-1][:160]))
            work = re.findall(r'work per day ([\d.]+) ms, at most ([\d.]+) ms', text)
            if not wrong or not all(w.startswith('missing in the log') for w in wrong): break
        results.append((name, about, wrong, work[-1] if work else None, time.time() - t0))
        print('%-13s %s  (%.0f s)%s' % (name, 'ok   ' if not wrong else 'WRONG', time.time() - t0, '  mod work per day %s ms, at most %s ms' % work[-1] if work else ''), flush=True)
        for w in wrong[:8]: print('              ' + w, flush=True)
    bad = [r for r in results if r[2]]
    print('\n%d of %d scenarios passed' % (len(results) - len(bad), len(results)))
    sys.exit(1 if bad else 0)


main()
