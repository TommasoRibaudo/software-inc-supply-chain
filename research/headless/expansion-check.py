"""Do the links still work after an update of PapaGordon's expansions?  python expansion-check.py WORK OUT

Meant to run every day. Without an update it only asks Steam for the dates and stops. After an update it plays new games
with the new versions, without a window, and looks whether all links are there and are used. The last line is always one of:
  RESULT OK ...     nothing new, or the new versions work
  RESULT WAIT ...   cannot test yet (Steam is off or still downloading). Becomes FAIL after two days
  RESULT FAIL ...   needs a person. RESULT FAIL-KNOWN is the same problem again, already reported
--reported  remembers that the last problem was reported, so that it is not reported every day
--force     tests even when nothing is new
--expect 12 asks for another number of links, to see a FAIL on purpose. Nothing is remembered then
"""
import argparse, glob, json, os, re, shutil, subprocess, sys, time, urllib.parse, urllib.request
from concurrent.futures import ThreadPoolExecutor
HERE = os.path.dirname(os.path.abspath(__file__))
IDS = {'3818468341': 'Software Expansion', '3819013764': 'Gaming Expansion', '3816253951': 'Hardware Expansion'}
# Packs, and how many links the mod then makes. The packs stand in another order on purpose: that must not matter.
# With Hardware Expansion computers must be built from parts as well
GAMES = [('Gaming Expansion,Hardware Expansion,Software Expansion', 11), ('Software Expansion', 9), ('Hardware Expansion', 0)]
PARTS = {'Processor', 'Motherboard', 'Memory', 'Drive', 'Case', 'Power Supply'}; KINDS = 9
NEW = {'Team Projects': 'Developer Tools', 'Asset Library': 'Database Software', 'Render Pipeline': 'Database Software', 'Sound Library': 'Database Software'}
DAYS = 2 * 24 * 3600

p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
p.add_argument('work'); p.add_argument('out')
p.add_argument('--game', default=r'F:\SteamLibrary\steamapps\common\Software Inc')
p.add_argument('--reported', action='store_true'); p.add_argument('--force', action='store_true'); p.add_argument('--expect', type=int)
a = p.parse_args()
MEMORY = os.path.join(a.out, 'expansion-check.json')
os.makedirs(a.out, exist_ok=True)
state = json.load(open(MEMORY)) if os.path.exists(MEMORY) else {}


def end(word, text, key=None):
    """key: what the problem is about, so that the same one is reported once"""
    if word == 'FAIL':
        if state.get('reported') == key: word = 'FAIL-KNOWN'
        state['last'] = key
    if word != 'WAIT': state.pop('waiting', None)
    if word == 'OK': state.pop('reported', None); state.pop('last', None)
    if not a.expect:
        with open(MEMORY + '.new', 'w') as f: json.dump(state, f, indent=1)
        os.replace(MEMORY + '.new', MEMORY)
    print('RESULT %s %s' % (word, text)); sys.exit(1 if word == 'FAIL' else 0)


def wait(why, key):
    now = time.time(); since = state.get('waiting') or {}
    if since.get('key') != key: since = {'key': key, 'since': now}
    state['waiting'] = since
    if now - since['since'] < DAYS: end('WAIT', why)
    word = 'FAIL-KNOWN' if state.get('reported') == key else 'FAIL'
    state['last'] = key
    with open(MEMORY, 'w') as f: json.dump(state, f, indent=1)
    print('RESULT %s The new versions could not be tested for more than two days: %s' % (word, why)); sys.exit(1 if word == 'FAIL' else 0)


def online():
    q = {'itemcount': len(IDS)}
    for i, x in enumerate(IDS): q['publishedfileids[%d]' % i] = x
    r = urllib.request.urlopen('https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/', urllib.parse.urlencode(q).encode(), 30)
    return {d['publishedfileid']: d.get('time_updated') if d.get('result') == 1 else None for d in json.load(r)['response']['publishedfiledetails']}


def installed():
    t = open(os.path.join(os.path.dirname(os.path.dirname(a.game)), 'workshop', 'appworkshop_362620.acf'), encoding='utf8').read()
    t = t[t.index('"WorkshopItemsInstalled"'):].split('"WorkshopItemDetails"')[0]
    return {x: int(m.group(1)) if (m := re.search(r'"%s"\s*\{[^}]*"timeupdated"\s*"(\d+)"' % x, t)) else None for x in IDS}


def test(packs, links, copy):
    """Plays one new game of a year and gives the problems found"""
    out = os.path.join(a.out, 'expansion-check-%d' % copy); shutil.rmtree(out, ignore_errors=True)
    r = subprocess.run([sys.executable, os.path.join(HERE, 'run.py'), a.work, out, '--packs', packs, '--start', 'NEW:2000', '--seeds', str(int(time.time()) % 1000000 + copy),
                        '--mod', 'on', '--days', '12', '--parallel', '1', '--first', str(copy), '--game', a.game, '--note', 'Automatic check after an update of the expansions'],
                       stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding='utf8', errors='replace', cwd=HERE, timeout=900)
    print('--- %s\n%s' % (packs, r.stdout.strip()), flush=True)
    results = glob.glob(os.path.join(out, 'NEW-*.json'))
    if r.returncode or not results: return ['the test game could not be played: ' + (r.stdout.strip().split('\n') or ['?'])[-1]]
    log = open(os.path.join(a.work, 'i%d' % copy, 'log.txt'), encoding='utf8', errors='replace').read(); bad = []
    n = len(packs.split(','))
    if 'packs switched on: %d of %d' % (n, n) not in log: bad.append('not all expansions could be switched on, one may have a new name')
    made = re.findall(r'Supply Chain Contracts: (\d+) links between products(, and companies)?', log)
    if not links: pass
    elif not made: bad.append('the mod made no links')
    elif int(made[-1][0]) != links: bad.append('%s links instead of %d' % (made[-1][0], links))
    elif not made[-1][1]: bad.append('no companies that make the tools')
    bad += re.findall(r'Supply Chain Contracts: (no links between products.*|no computer parts.*|another mod changes.*)', log)
    parts = re.findall(r'Supply Chain Contracts: computers need parts, (\d+) kinds', log)
    if 'Hardware' in packs and not parts: bad.append('computers are not built from parts')
    elif parts and int(parts[-1]) != KINDS: bad.append('%s kinds of computer parts instead of %d' % (parts[-1], KINDS))
    d = json.load(open(results[0], encoding='utf8')); kind = {x['id']: x['type'] for x in d['products']}; used = 0
    whole = 0
    for x in d['products']:
        tools = x['tools'] or []; tools = tools.values() if isinstance(tools, dict) else tools
        for g in x['groups'] or []: used += g in NEW and NEW[g] in [kind.get(t) for t in tools if isinstance(t, int)]
        whole += x['type'] == 'Personal Computer' and PARTS <= {kind.get(t) for t in tools if isinstance(t, int)}
    print('products %d, with a new feature and its tool %d, computers with all six parts %d' % (len(kind), used, whole), flush=True)
    if 'Hardware' in packs and not whole: bad.append('no computer is built from parts')
    if links and not used: bad.append('no company uses the new features')
    return bad


if a.reported:
    if state.get('last'): state['reported'] = state['last']
    with open(MEMORY, 'w') as f: json.dump(state, f, indent=1)
    print('remembered'); sys.exit()
try: new = online()
except Exception as e: wait('Steam did not answer (%s)' % e, 'offline')
have = installed()
for x, name in IDS.items():
    if new.get(x) is None: end('FAIL', '%s is no longer public on the Workshop' % name, 'gone ' + x)
    if have[x] is None: end('FAIL', '%s is not installed on this computer any more, so it cannot be tested' % name, 'missing ' + x)
late = [IDS[x] for x in IDS if have[x] < new[x]]
if late: wait('Steam has not downloaded the update of %s yet' % ' and '.join(late), 'download %s' % sorted(new.items()))
if state.get('checked') == have and not a.force and not a.expect: end('OK', 'no updates')
if b'steam.exe' not in subprocess.run(['tasklist'], stdout=subprocess.PIPE).stdout.lower(): wait('Steam is not running', 'steam')
changed = ', '.join(IDS[x] for x in IDS if (state.get('checked') or {}).get(x) != have[x]) or 'nothing new, forced'


def twice(job):
    """One bad match can be bad luck, two in a row are a problem"""
    copy, (packs, links) = job
    for again in range(2):
        try: bad = test(packs, a.expect or links, copy)
        except subprocess.TimeoutExpired: bad = ['the test game did not finish in 15 minutes']
        if not bad: break
    return ['with %s: %s' % (packs.replace(',', ', '), b) for b in bad]


# Game copies 6, 7 and 8, two at a time: each needs over 2 GB of memory
with ThreadPoolExecutor(2) as pool: problems = sum(pool.map(twice, enumerate(GAMES, 6)), [])
if problems: end('FAIL', 'Updated: %s. %s' % (changed, '; '.join(problems)), 'test %s' % sorted(have.items()))
state['checked'] = have
end('OK', 'the links work with the new versions. Updated: ' + changed)
