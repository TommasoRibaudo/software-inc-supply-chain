"""Who wins the computer parts the player sells, and was the winner newer?  python lost.py PARENT GROUP RUN [RUN ...]"""
import json,glob,sys
from collections import Counter,defaultdict
S,folder=sys.argv[1:3]; SPEC={'Processor':'Hardware','Memory':'Hardware','Storage':'Hardware','Computer Case':'3D','Motherboard':'System'}
for q in sys.argv[3:]:
    a=w=0; cont=cw=0; profit=units=0; mk=defaultdict(lambda:[0,0]); n=0; lost=Counter()
    for f in glob.glob('%s/%s/%s/*_on.json'%(S,folder,q)):
        n+=1; d=json.load(open(f,encoding='utf8')); P={p['id']:p for p in d['products']}; me=next(c['id'] for c in d['companies'] if c['player']); g={me}|{c['id'] for c in d['companies'] if c.get('owner')==me}
        mine={p['type']:p for p in d['products'] if p['dev']==me}
        for v in (l.split('|') for l in (d['orders'] or '').split('\n')[1:]):
            if v[0]=='D' and int(v[2]) in P: units+=float(v[6]); profit+=float(v[6])*(float(v[3])-P[int(v[2])]['hardware'])
        for l in d['ledger'].split('\n')[1:]:
            v=l.split('|'); b,p=int(v[0]),int(v[1]); t=v[2]
            if b not in P or p not in P or float(v[9])<=0 or P[b]['dev'] in g or t not in mine or t not in SPEC or P[b]['release']<2001.5: continue
            s=SPEC[t]; a+=1; won=P[p]['dev']==me; w+=won; late=P[b]['release']>=2003; mk[late][0]+=won; mk[late][1]+=1
            newer=P[p]['tech'].get(s,0)>mine[t]['tech'].get(s,0)
            if not newer: cont+=1; cw+=won
            else: lost[t]+=1
    print('%-14s %d matches | won %d of %d (%.1f%%) | computers until 2002: %d/%d, from 2003: %d/%d | lost to a newer part %d, lost to one as old or older %d | %.1fM units, profit/match $%.0fM'%(q,n,w,a,100*w/a,*mk[False],*mk[True],a-cont,cont-cw,units/1e6,profit/1e6/n))
