"""What a rule does to ordinary products in ten-year markets without a player.
  python normal-products.py OFF ON...     folders of hold-cells.py with the same worlds and seeds"""
import json,glob,math,os,statistics as st,sys
def m(v):
    a=sum(v)/len(v); return a,2*math.sqrt(sum((x-a)**2 for x in v)/(len(v)-1)/len(v))
def look(f):
    d=json.load(open(f,encoding='utf8')); P={p['id']:p for p in d['products']}; pl={c['id'] for c in d['companies'] if c['player']}
    new=[p for p in d['products'] if p['release']>=2001 and p['release']<2009.5 and not p['inHouse'] and p['dev'] not in pl and p['price']>=1]
    def excl(p): return p['oss'] and all(i in P and P[i]['dev']==p['dev'] for i in p['oss'])
    ex={p['dev'] for p in d['products'] if excl(p) and p['release']>=1997}
    g={'apps on several makers\' systems':[p for p in new if p['oss'] and not excl(p)],
       'software without a system':[p for p in new if not p['oss'] and p['type']!='Operating System'],
       'systems, maker has no exclusive':[p for p in new if p['type']=='Operating System' and p['dev'] not in ex],
       'systems, maker has an exclusive':[p for p in new if p['type']=='Operating System' and p['dev'] in ex]}
    o={}
    for k,v in g.items():
        o[k,'number']=len(v); o[k,'income all $bn']=sum(p['income'] for p in v)/1e9
        if v: o[k,'income each $M']=sum(p['income'] for p in v)/len(v)/1e6; o[k,'median $M']=st.median(p['income'] for p in v)/1e6; o[k,'copies each k']=sum(p['units'] for p in v)/len(v)/1e3; o[k,'quality']=sum(p['quality'] for p in v)/len(v); o[k,'price']=sum(p['price'] for p in v)/len(v)
    return o
def load(n): return {os.path.basename(f):look(f) for f in glob.glob(n+'/*.json')}
off=load(sys.argv[1])
for n in sys.argv[2:]:
    a=load(n); print('\n==',n,'minus rule off,',len(a),'pairs')
    for k in [k for k in next(iter(off.values()))]:
        q=[(a[f][k],off[f][k]) for f in off if f in a and k in a[f] and k in off[f]]
        if len(q)<4: print('  %-34s %-15s only %d pairs'%(k+(len(q),))); continue
        d=m([x-y for x,y in q]); b=m([y for x,y in q])[0]
        print('  %-34s %-15s %9.2f -> %9.2f  %+.1f%% +- %.1f%% %s'%(k+(b,b+d[0],100*d[0]/b,100*d[1]/b,'<--' if abs(d[0])>d[1] else '')))
