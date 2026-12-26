"""Platforms at the end of each match, with and without the rules: python plat.py ON OFF"""
import glob,json,sys,statistics as st
for f in sys.argv[1:]:
    R=[]
    for x in sorted(glob.glob(f+'/*.json')):
        d=json.load(open(x,encoding='utf8')); C={c['id']:c for c in d['companies']}; s=d['platforms']
        E={int(l.split('|')[1]):float(l.split('|')[2]) for l in (d['stores'] or '').split('\n') if l[:1]=='E'}; paid=sum(float(l.split('|')[5]) for l in (d['stores'] or '').split('\n') if l[:1]=='L')
        need=[p for p in d['products'] if p['release']<=d['date']]
        R.append((len(s),st.mean([p['cut'] for p in s]) if s else 0,max([p['share'] for p in s],default=0),sum(p['users']>1e6 for p in s),sum(len(p['tools'] or [])>0 for p in s),min([p['founded'] for p in s],default=0),sum(E.values())/1e6,paid/1e6))
        print(x[-26:-5],'date',round(d['date']),'platforms',R[-1][0],'big',R[-1][3],'with tools',R[-1][4],'first',R[-1][5],'cut %.2f top share %.2f commission %.0fM paid %.1fM'%(R[-1][1],R[-1][2],R[-1][6],R[-1][7])) if '-v' in sys.argv else 0
    if R: print(f.split('/')[-1],len(R),'matches: platforms %s, cut %.3f, top share %.2f, commission %.0fM, to tools %.1fM (%.1f%%)'%(sorted(r[0] for r in R),*(st.mean(r[i] for r in R) for i in (1,2,6,7)),100*sum(r[7] for r in R)/max(1e-9,sum(r[6] for r in R))))
