# o12c (13/11/2026): portões de garagem, portas de enrolar e portas das casas novas → Resources/Povoamento/passagens_portas.json
# Sem abrir a cena: lê os .glb dos modelos (só leitura) e as poses das casas do levantamento do o12i (levantamento.json).
# Peça de passagem = quad vertical fino (< 15 cm), com o pé a < 0,7 m do chão, 1,8–3,0 m de altura e 0,6–6 m de largura.
# glTFast importa com x → −x (conferido: Vila_Casa3 tem frente_local −x e o portão no x = +2 do .glb).
import json, math, sys, os
sys.path.insert(0, os.path.dirname(__file__))
from componentes import ler, comps
import numpy as np
R = r"D:/Pipa Verse/Pipa-Verse"
CEN = R + "/PipaVerse-Unity63/Assets/PipaVerse/Cenario"
MODELOS = {
    "Vila_Casa1": CEN + "/CasasNovas/Vila_Casa1.glb", "Vila_Casa2": CEN + "/CasasNovas/Vila_Casa2.glb",
    "Vila_Casa3": CEN + "/CasasNovas/Vila_Casa3.glb", "Praca_Casa1": CEN + "/CasasNovas/Praca_Casa1.glb",
    "Praca_Casa2": CEN + "/CasasNovas/Praca_Casa2.glb",
    "CasaFavela_A": CEN + "/CasasFavelaLN/CasaFavela_A.glb", "CasaFavela_B": CEN + "/CasasFavelaLN/CasaFavela_B.glb",
    "CasaFavela_C": CEN + "/CasasFavelaLN/CasaFavela_C.glb", "CasaFavela_D": CEN + "/CasasFavelaLN/CasaFavela_D.glb",
}
def passagens(f):
    j, acc = ler(f); out = []
    for m in j['meshes']:
        if m['name'].upper().startswith('COL'): continue
        for pr in m['primitives']:
            pos = acc(pr['attributes']['POSITION']).astype(np.float64); idx = acc(pr['indices']).astype(np.int64)
            for c in comps(pos, idx):
                p = pos[c]; mn = p.min(0); mx = p.max(0); s = mx - mn
                if mn[1] > 0.7 or not (1.8 <= s[1] <= 3.0) or len(c) > 12: continue   # parede inteira (com vãos) tem muito mais vértices
                if s[0] < 0.15 and 0.6 <= s[2] <= 6:   # plano x = const (porta na parede lateral do .glb)
                    out.append(dict(x0=-mx[0], x1=-mn[0], z0=mn[2], z1=mx[2], eixo='z', largura=float(s[2]), n=len(c)))
                elif s[2] < 0.15 and 0.6 <= s[0] <= 6:  # plano z = const
                    out.append(dict(x0=-mx[0], x1=-mn[0], z0=mn[2], z1=mx[2], eixo='x', largura=float(s[0]), n=len(c)))
    # tira duplicatas (vidro dos dois lados, moldura + folha): mesmo centro a < 30 cm
    uniq = []
    for o in out:
        cx = (o['x0'] + o['x1']) / 2; cz = (o['z0'] + o['z1']) / 2
        if any(abs(cx - (u['x0'] + u['x1']) / 2) < 0.3 and abs(cz - (u['z0'] + u['z1']) / 2) < 0.3 for u in uniq): continue
        uniq.append(o)
    return uniq
locais = {m: passagens(f) for m, f in MODELOS.items() if os.path.exists(f)}
for m, l in locais.items(): print(m, len(l), [(round(float(o['x0']+o['x1'])/2,2), round(float(o['z0']+o['z1'])/2,2), o['eixo'], round(o['largura'],2), o['n']) for o in l])
lev = json.load(open(R + "/tools/agentes_2026-11-12/o12i/levantamento.json", encoding='utf-8'))
saida = []
for h in lev:
    if not h.get('ativo', True) or h['modelo'] not in locais: continue
    th = math.radians(h['rotY']); cs, sn = math.cos(th), math.sin(th); sx, _, sz = h['escala']; px, _, pz = h['pos']
    def W(x, z):
        x *= sx; z *= sz
        return (px + x * cs + z * sn, pz - x * sn + z * cs)
    for o in locais[h['modelo']]:
        if o['eixo'] == 'x': a = W(o['x0'], (o['z0'] + o['z1']) / 2); b = W(o['x1'], (o['z0'] + o['z1']) / 2)
        else: a = W((o['x0'] + o['x1']) / 2, o['z0']); b = W((o['x0'] + o['x1']) / 2, o['z1'])
        c = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2); u = (b[0] - a[0], b[1] - a[1]); L = math.hypot(*u)
        if L < 0.3: continue
        # normal para fora da casa (do centro da casa para a porta)
        nx, nz = -u[1] / L, u[0] / L
        if (c[0] - px) * nx + (c[1] - pz) * nz < 0: nx, nz = -nx, -nz
        saida.append(dict(c=[round(c[0], 3), round(c[1], 3)], u=[round(u[0] / L, 4), round(u[1] / L, 4)], n=[round(nx, 4), round(nz, 4)],
                          meia=round(L / 2, 3), casa=h['nome'], garagem=L >= 2.0))
dest = R + "/tools/agentes_2026-11-12/o12c_novo/passagens_portas.json"
json.dump({"origem": "o12c gerar_passagens.py + o12i levantamento.json (13/11/2026)", "passagens": saida}, open(dest, 'w', encoding='utf-8'), ensure_ascii=False)
print(len(saida), "passagens;", sum(1 for s in saida if s['garagem']), "garagens/portas largas ->", dest)
