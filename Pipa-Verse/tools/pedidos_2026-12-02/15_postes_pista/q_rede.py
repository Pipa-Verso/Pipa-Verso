# Item 15: postes/fios da rede (nomes de poste/fio/cabo) com posição dentro da área das 3 pistas (±17 m do centro) — só leitura da cena.
from ler_cena import *
centros={'laje':(-74,231),'vila':(72,-92),'centro':(419,377)}
for k,(cx,cz) in centros.items():
    print('==',k)
    for t in tr:
        n=name(t)
        if not re.search(r'poste|fio|cabo|ramal|RE_|Fiacao',n,re.I): continue
        p=world(t)[:3,3]
        if abs(p[0]-cx)<17 and abs(p[2]-cz)<17: print('  ',path(t),np.round(p,2))
