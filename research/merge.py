import json, csv, collections, sys, re
rows=[]
for c in "ABCDE":
    for r in json.load(open(f"research/raw/{c}.json")): rows.append(r)
seen={}; dup=[]
for r in rows:
    k=re.sub(r'[^a-z0-9]','',r['name'].lower())
    if k in seen: dup.append((r['name'],seen[k]))
    seen[k]=r['category']
print("total",len(rows),"dupes",dup)
F=collections.Counter(f for r in rows for f in r.get('features',[]))
print("features",F.most_common())
def bucket(s,keys):
    s=(s or '').lower()
    for k in keys:
        if s.startswith(k): return k
    return 'other'
print("price",collections.Counter(bucket(r['price'],['free+ads','freemium','free','paid']) for r in rows))
print("status",collections.Counter(bucket(r['status'],['active','slow','discontinued']) for r in rows))
print("open",collections.Counter(r['open_source'] for r in rows))
print("cat",collections.Counter(r['category'][:1] for r in rows))
print("incidents",sum(1 for r in rows if r.get('incidents')))
print("win",sum('windows' in r['platforms'].lower() for r in rows))
for c in "ABCDE":
    sub=[r for r in rows if r['category'].startswith(c)]
    print(c,'open',sum(r['open_source'] for r in sub),'paidish',sum(bool(re.match('(paid|freemium)',r['price'].lower())) for r in sub),'active',sum(r['status'].lower().startswith('active') for r in sub))
with open("research/catalogue.csv","w",newline="") as f:
    w=csv.writer(f); cols=["name","vendor","category","platforms","status","price","licence","open_source","features","other_features","strengths","complaints","incidents","url","sources"]
    w.writerow(cols)
    for r in rows: w.writerow([("; ".join(r[c]) if isinstance(r.get(c),list) else r.get(c,"")) for c in cols])
json.dump(rows,open("research/catalogue.json","w"),indent=1)
