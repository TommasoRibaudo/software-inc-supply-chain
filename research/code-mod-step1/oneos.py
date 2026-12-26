import json
exec(open('osgap.py').read().split('V={}')[0])
for x in OFF+ON:
    d=L(x);N={c['id']:c['name'] for c in d['companies']};o=[q for q in d['products'] if q['type']=='Operating System' and q['cat']=='Computer']
    print(x,' | '.join('%.1f q%.2f $%.0f %.1fM u%.1fM %s'%(q['release'],q['quality'],q['price'],(q['units']-(U[q['id']]['units'] if q['id'] in U else 0))/1e6,q['users']/1e6,(N.get(q['dev'])or'?')[:9]) for q in sorted(o,key=lambda q:-(q['units']-(U[q['id']]['units'] if q['id'] in U else 0)))[:5]))
q=next(q for q in L('ge00')['products'] if q['type']=='Operating System' and q['cat']=='Computer' and round(q['release'],1)==1991.9)
for x in('ge00','offc00','pay00','payc00'):
    d=L(x);q=next(q for q in d['products'] if q['type']=='Operating System' and q['cat']=='Computer' and round(q['release'],1)==1991.9);print(x,{k:v for k,v in q.items()})
    print('   users of it (tools):',sum(q['id'] in r['tools'] for r in d['products']))
