# P05 (G) — sobre os setores JÁ regerados (23/11 16:09): postes DESLIGADOS desde 08/10 pela malha viária (estavam no asfalto) que
# ainda seguram cabos LIGADOS (fio pendurado no ar). Conserto: religar o poste no ponto mais perto FORA do asfalto (calçada/chão),
# apoiado no chão, e prender as pontas desses cabos na cruzeta/isolador dele. Saída: plano2.json e plano2_unity.txt.
import io, contextlib, json, numpy as np, collections
src = open("censo_depois.py", encoding="utf-8").read().split("# ---------- censo DEPOIS")[0]
ns = {}
with contextlib.redirect_stdout(io.StringIO()): exec(src, ns)
postes, antes, cabos, t, fixacao, mover, pontas, s_de = ns["postes"], ns["antes_real"], ns["cabos"], ns["t"], ns["fixacao"], ns["mover"], ns["pontas"], ns["s_de"]
cs = {}; exec(open("calcada_perto.py", encoding="utf-8").read().split("res = []")[0], cs)
def chao(x, z):
    "superfícies (colisores) e o topo do chão em (x,z)"
    S = cs["SET"]; nomes = cs["superf"](x, z, S + f"Perto_{int(np.floor(x/50))}_{int(np.floor(z/50))}.unity") | cs["superf"](x, z, S + "../ReeloCity.unity")
    return nomes
so = {}; exec(open("sob_poste.py", encoding="utf-8").read().split("LIBS = {}; OBJS = {}")[0], so)
from asset_mesh import biblioteca_tri
_L, _O = {}, {}
def chao_y(x, z, ymax):
    "altura exata do chão (colisores, interpolada no triângulo) em (x,z), o mais alto abaixo de ymax; e o nome"
    best = (None, None)
    for f in [so["SET"] + f"Perto_{int(np.floor(x/50))}_{int(np.floor(z/50))}.unity", so["SET"] + "../ReeloCity.unity"]:
        if f not in _O: _O[f] = list(so["objs"](f))
        for nome, tp, Wm, fid, guid in _O[f]:
            if tp != "64" or nome.startswith(("Poste", "Fios", "Ramal")): continue
            p = so["mp"].get(guid)
            if p is None: continue
            if p not in _L:
                try: _L[p] = biblioteca_tri(p)
                except Exception: _L[p] = {}
            ent = _L[p].get(fid) or (list(_L[p].values())[0] if len(_L[p]) == 1 else None)
            if not ent: continue
            _, P, T = ent; Pw = P @ Wm[:3, :3].T + Wm[:3, 3]
            if not (Pw[:, 0].min() <= x <= Pw[:, 0].max() and Pw[:, 2].min() <= z <= Pw[:, 2].max()): continue
            A, B, C = Pw[T[:, 0]], Pw[T[:, 1]], Pw[T[:, 2]]
            den = (B[:, 2] - C[:, 2]) * (A[:, 0] - C[:, 0]) + (C[:, 0] - B[:, 0]) * (A[:, 2] - C[:, 2])
            ok = np.abs(den) > 1e-9; den = np.where(ok, den, 1)
            l1 = ((B[:, 2] - C[:, 2]) * (x - C[:, 0]) + (C[:, 0] - B[:, 0]) * (z - C[:, 2])) / den
            l2 = ((C[:, 2] - A[:, 2]) * (x - C[:, 0]) + (A[:, 0] - C[:, 0]) * (z - C[:, 2])) / den; l3 = 1 - l1 - l2
            m = ok & (l1 >= -1e-6) & (l2 >= -1e-6) & (l3 >= -1e-6)
            if not m.any(): continue
            ys = (l1 * A[:, 1] + l2 * B[:, 1] + l3 * C[:, 1])[m]; ys = ys[ys < ymax]
            if len(ys) and (best[0] is None or ys.max() > best[0]): best = (float(ys.max()), nome)
    return best
rt = json.load(open("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/Trafego/rede_trafego.json"))
seg = [(np.array(a), np.array(b)) for f in rt["faixas"] for a, b in zip(f["pts"][:-1], f["pts"][1:])]
def faixa(x, z):
    best = (1e9, None)
    for a, b in seg:
        d = b - a; tt = np.clip(np.dot([x, z] - a, d) / max(np.dot(d, d), 1e-9), 0, 1); q = a + d * tt; dd = np.linalg.norm(q - [x, z])
        if dd < best[0]: best = (dd, q)
    return best
ativo = {o["raiz_poste"] + "@" + o["cena"]: o["ativo"] for o in t if o["raiz_poste"] and o["nome"] == o["raiz_poste"]}
por = collections.defaultdict(list)
for r in antes:
    if r["d"] < 3 and not ativo.get(r["poste"], True): por[r["poste"]].append(r)
movs, ctrl = [], collections.defaultdict(dict)
for k, rs in por.items():
    v = postes[k]; W = np.vstack([P for _, P, _ in v["partes"]]); pe = W[W[:, 1] < W[:, 1].min() + 0.5].mean(0)   # pé visível
    df, q = faixa(pe[0], pe[2]); n = (pe[[0, 2]] - q); n = n / np.linalg.norm(n) if np.linalg.norm(n) > 1e-3 else np.array([1.0, 0.0])
    alvo = None
    if "Asfalto" not in chao(pe[0], pe[2]): alvo = pe[[0, 2]].copy()
    for d in (np.arange(0.1, 6.01, 0.1) if alvo is None else []):   # afasta da faixa, na perpendicular, até sair do asfalto (meio da calçada se houver)
        x, z = pe[[0, 2]] + n * d; s = chao(x, z)
        if "Asfalto" in s: continue
        faixa_ini = d; fim = d
        for d2 in np.arange(d + 0.1, d + 3.01, 0.1):
            s2 = chao(*(pe[[0, 2]] + n * d2))
            if "Asfalto" in s2 or ("Calcadas" in s and "Calcadas" not in s2): break
            fim = d2
        meio = (faixa_ini + fim) / 2 if "Calcadas" in s else faixa_ini + 0.4
        alvo = pe[[0, 2]] + n * meio; break
    if alvo is None: print("SEM LUGAR", k); continue
    # chão no alvo (topo do colisor): calçada 0,15/0,16, senão o chão mais alto achado pelos colisores
    sup = chao(*alvo); yc, nc = chao_y(alvo[0], alvo[1], pe[1] + 1.5)
    dvis = np.array([alvo[0] - pe[0], 0.0, alvo[1] - pe[2]])
    if yc is not None: dvis[1] = yc - pe[1]   # pé visível apoiado no chão
    movs.append(dict(tipo="G_religar", poste=v["nome"], cena=v["cena"], cam=v.get("cam"), de=v["o"].round(3).tolist(), para=(v["o"] + dvis).round(3).tolist(),
                     desl=round(float(np.linalg.norm(dvis[[0, 2]])), 3), dy=round(float(dvis[1]), 3), chao=sorted(sup), chao_y=yc, chao_nome=nc, faixa_m=round(float(faixa(*alvo)[0]), 2)))
    mover(v, dvis)
    for r in rs:   # pontas presas neste poste vão à cruzeta/isolador no lugar novo
        q2, d2 = fixacao(k, r["e"] + dvis)
        e = r["e"]; q3, d3 = fixacao(k, e)
        ctrl[r["ci"]][r["s"]] = q3 - e
# simular e medir
def deformar(c, cc):
    xs = sorted(cc); vs = [cc[s] for s in xs]
    if xs[0] > 0.0: xs = [0.0] + xs; vs = [np.zeros(3)] + vs
    if xs[-1] < 1.0: xs = xs + [1.0]; vs = vs + [np.zeros(3)]
    s = np.clip(s_de(c, c["W"]), 0, 1); return c["W"] + np.stack([np.interp(s, xs, [v[i] for v in vs]) for i in range(3)], 1)
dep = []
for ci, cc in ctrl.items():
    c = cabos[ci]; W2 = deformar(c, cc); a, b, L = pontas(W2)
    for s, e in ((0.0, a), (1.0, b)):
        if s in cc:
            k = [r["poste"] for r in por_all if r["ci"] == ci and r["s"] == s][0] if False else None
    dep.append((c["rf"], c["nome"], [round(float(np.linalg.norm(cc[s])), 3) for s in sorted(cc)]))
# conferência: distância final de cada ponta tratada à fixação do poste religado
fin = []
for k, rs in por.items():
    for r in rs:
        c = cabos[r["ci"]]; W2 = deformar(c, ctrl[r["ci"]]); a, b, L = pontas(W2); e = a if r["s"] == 0.0 else b
        q, d = fixacao(k, e); fin.append((c["rf"], c["nome"], k, round(float(d), 3)))
plano = dict(movimentos=movs, deformacoes=[dict(cabo=cabos[ci]["nome"], raiz=cabos[ci]["rf"], cena=cabos[ci]["cena"], a=cabos[ci]["a"].round(3).tolist(), b=cabos[ci]["b"].round(3).tolist(),
                                                ctrl=[[float(s), [round(float(x), 4) for x in cc[s]]] for s in sorted(cc)]) for ci, cc in ctrl.items()], pontas_finais=fin)
json.dump(plano, open("plano2.json", "w"), indent=1)
f = lambda v: ",".join(f"{x:.4f}" for x in v)
L = [f"MOV|G_religar|{m['poste']}|{f(m['de'])}|{f([m['para'][i] - m['de'][i] for i in range(3)])}|ATIVAR" for m in movs]
L += [f"DEF|{d['cabo']}|{f(d['a'])}|{f(d['b'])}|" + ";".join(f"{s:.4f}:{f(v)}" for s, v in d["ctrl"]) for d in plano["deformacoes"]]
open("plano2_unity.txt", "w", encoding="utf-8").write("\n".join(L) + "\n")
for m in movs: print(m)
print("pontas finais (m):", fin)
