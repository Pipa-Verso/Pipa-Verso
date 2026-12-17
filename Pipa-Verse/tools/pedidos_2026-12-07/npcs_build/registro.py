import json, os, collections, datetime
O = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63"; W = r"D:\Pipa Verse\PipaVerse-Web"; BS = chr(92)
car = json.load(open(os.path.join(W, 'web_origem.json'), encoding='utf-8'))
dif = [l.strip() for l in open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'diferentes.txt'), encoding='utf-8') if l.strip()]
c = collections.Counter(); ex = collections.defaultdict(list)
for f in dif:
    rel = 'Assets/PipaVerse/' + f; k = [x for x in (rel, rel.replace('/', BS)) if x in car]
    so = os.stat(os.path.join(O, rel)); st = f'{so.st_size} {int(so.st_mtime)}'
    d = os.path.join(W, rel); dm = datetime.datetime.fromtimestamp(os.stat(d).st_mtime).strftime('%d/%m %H:%M') if os.path.exists(d) else '-'
    om = datetime.datetime.fromtimestamp(so.st_mtime).strftime('%d/%m %H:%M')
    t = 'sem registro' if not k else ('registro = original' if car[k[0]] == st else 'registro diferente')
    c[t] += 1; ex[t].append((f, 'orig ' + om, 'copia ' + dm, car[k[0]] if k else ''))
print(dict(c))
for t, l in ex.items():
    print('==', t)
    for e in l[:4]: print(e)
