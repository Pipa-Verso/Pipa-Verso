# -*- coding: utf-8 -*-
"""
P04 (24/11/2026, sem Unity): prova SINTÉTICA de TODOS os lugares de banco da tabela medida (bancos_cidade.json, 67 bancos, 134
lugares, 47 girados) e da cadeira de plástico (cadeira.gltf, malha ABERTA), com os 3 corpos do pedido (perna medida no Play pela
prova do T29): Malandro 1,80 m, morador 11 (1,45 m) e morador 01 (1,31 m).
Corpo: cápsulas com as medidas reais da perna (coxa, canela, tornozelo, pé) e a espessura de pele do Genies (0,093 sob o quadril e
0,084 no meio da coxa, × escala) na pose "sentado" de hoje (coxa na horizontal, canela na vertical, quadril 10 cm baixo).
Busca = a mesma do AssentoNpc (menor ida à frente; subida pelo bumbum a 1 mm do topo; teto 0,32 m).
Medidas (malha × malha, as duas direções):
  - corpo dentro do assento: banco (malha FECHADA) por paridade de cascas; cadeira (malha ABERTA) por FACE DE TRÁS: raio do vértice
    para cima/para a frente encontra a face pelo lado de trás a menos de 6 cm;
  - assento dentro do corpo: vértice do banco/cadeira dentro de alguma cápsula do corpo (folga 1 mm);
  - quadril apoiado: folga do bumbum até o topo (mm); pés: canela até 12° e ponta do pé até 33° (LEI 35°), joelho 0–140°; quem não
    alcança fica com o pé pendurado natural (decisão de 23/11).
Saída: bancos/prova_assentos.txt
"""
import os, sys, json, math, glob, struct
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import prova_bancos as PB

AQUI = os.path.dirname(os.path.abspath(__file__))
TABELA = r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t29_banco_npc/etapa5/bancos_cidade.json"
CADEIRA = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Objetos/cadeira"
RECUO = 0.187
CORPOS = {   # perna medida nos ossos no Play (t29_banco5, 23/11): coxa, canela, pé, tornozelo (m)
    "Malandro (1,80 m)": (0.404, 0.349, 0.175, 0.083),
    "Morador 11 (1,45 m)": (0.326, 0.282, 0.142, 0.067),
    "Morador 01 (1,31 m)": (0.294, 0.257, 0.110, 0.061),
}
PERNA_BASE = 0.358 + 0.310

def capsulas(coxa, canela, pe, torn, baixo=0.10, assento_rel=0.0):
    """Cápsulas (p0, p1, raio) no referencial do lugar: origem = ponto do quadril no chão, +z = frente, y = altura sobre o chão.
    O quadril fica 'baixo' m abaixo do certo (pele sob o quadril encostada no topo 'assento_rel')."""
    esc = (coxa + canela) / PERNA_BASE
    pele_q, pele_c = 0.093 * esc, 0.084 * esc
    yq = assento_rel + pele_q - baixo
    w = 0.09 * esc
    caps = []
    for lado in (-1, 1):
        q = np.array([lado * w, yq, 0.0]); j = np.array([lado * w, yq, coxa]); t = np.array([lado * w, yq - canela, coxa])
        caps += [(q, j, pele_c), (j, t, 0.055 * esc)]
    caps.append((np.array([-0.12 * esc, yq + 0.01, -0.02]), np.array([0.12 * esc, yq + 0.01, -0.02]), pele_q))   # bacia/bumbum
    caps.append((np.array([0, yq + 0.10, -0.06 * esc]), np.array([0, yq + 0.55 * esc, -0.09 * esc]), 0.12 * esc))   # costas
    return caps, yq

def pontos_capsula(p0, p1, r, n=6, m=8):
    ax = p1 - p0; L = np.linalg.norm(ax); ax = ax / L
    u = np.cross(ax, [0, 1, 0]); u = u / np.linalg.norm(u) if np.linalg.norm(u) > 1e-6 else np.array([1, 0, 0.0]); v = np.cross(ax, u)
    pts = [p0 + ax * L * i / n + r * (math.cos(2 * math.pi * k / m) * u + math.sin(2 * math.pi * k / m) * v) for i in range(n + 1) for k in range(m)]
    for k in range(m):
        a = 2 * math.pi * k / m
        pts.append(p0 - ax * r * 0.7 + r * 0.7 * (math.cos(a) * u + math.sin(a) * v)); pts.append(p1 + ax * r * 0.7 + r * 0.7 * (math.cos(a) * u + math.sin(a) * v))
    return np.array(pts)

def dentro_capsula(x, p0, p1, r):
    ab = p1 - p0; t = np.clip(((x - p0) @ ab) / (ab @ ab), 0, 1)
    return np.linalg.norm(x - (p0 + np.outer(t, ab)), axis=1) < r - 0.001

class FaceDeTras:
    """Malha aberta: o ponto está atrás de uma face se o raio dele na direção d acha a face com normal no mesmo sentido (< 6 cm)."""
    def __init__(self, P, T):
        self.a, self.b, self.c = P[T[:, 0]], P[T[:, 1]], P[T[:, 2]]
        self.n = np.cross(self.b - self.a, self.c - self.a)
    def atras(self, o, d, dist=0.06):
        e1, e2 = self.b - self.a, self.c - self.a; h = np.cross(d, e2); a = np.einsum("ij,ij->i", e1, h)
        ok = np.abs(a) > 1e-12; f = np.zeros_like(a); f[ok] = 1.0 / a[ok]; s = o - self.a
        u = f * np.einsum("ij,ij->i", s, h); q = np.cross(s, e1); v = f * (q @ d); t = f * np.einsum("ij,ij->i", e2, q)
        hit = ok & (u >= 0) & (v >= 0) & (u + v <= 1) & (t > 1e-5) & (t < dist)
        return bool(np.any(hit & ((self.n @ d) > 0)))

def lugares():
    d = json.load(open(TABELA, encoding="utf-8")); out = []
    for b in d["bancos"]:
        F = np.array([b["fx"], 0, b["fz"]]); F /= np.linalg.norm(F); E = np.array([F[2], 0, -F[0]])
        cap = max(1, min(4, int(b["comp"] / 0.65)))
        for k in range(cap):
            bk = np.array([b["bx"], b["topo"], b["bz"]]) + E * ((k + 0.5) / cap - 0.5) * b["comp"] * 0.85
            out.append(dict(nome=b["nome"], k=k, borda=bk, F=F, topo=b["topo"], base=b["base"], fundo=b["fundo"],
                            giro=math.degrees(math.atan2(abs(F[0]), abs(F[2]))) % 90))
    return out

def malha_banco(nome):
    f = os.path.join(AQUI, "malhas", nome + ".npz")
    if not os.path.exists(f): return None
    d = np.load(f); return d["P"] + d["pos"], d["T"]

def busca(g_dentro, g_topo, caps_fn, borda, F, topo, base, teto=0.32):
    """A busca do AssentoNpc. Referencial: quadril no chão sob o ponto do lugar (borda − F×RECUO), +z = F."""
    yaw = math.atan2(F[0], F[2]); R = np.array([[math.cos(yaw), 0, math.sin(yaw)], [0, 1, 0], [-math.sin(yaw), 0, math.cos(yaw)]])
    org = np.array([borda[0], base, borda[2]]) - F * RECUO
    caps, yq = caps_fn
    pts_band = []; bumbum = []
    for i, (p0, p1, r) in enumerate(caps):
        pts = pontos_capsula(p0, p1, r)
        if i in (1, 3): continue                         # canelas: ficam fora da faixa (descem pelo IK do pé)
        pts_band.append(pts)
        if i == 4: bumbum.append(pts[pts[:, 1] < yq + 0.02])
    band = np.vstack(pts_band); bum = np.vstack(bumbum)
    W = lambda pts, s, f: org + (np.asarray(pts) + np.array([0, s, f])) @ R.T
    for kk in range(0, 2 * 30 + 1):
        f = (1 if kk % 2 == 1 else -1) * ((kk + 1) // 2) * 0.01
        if f < -0.05 or f > 0.30: continue
        tops = [g_topo(w) for w in W(bum, 0, f)]; tops = [(t, w) for t, w in zip(tops, W(bum, 0, f)) if t is not None and abs(t - topo) < 0.06]   # só o topo do ASSENTO (não o braço/encosto)
        if len(tops) < 8: continue
        s = min(max(max(t - w[1] for t, w in tops) + 0.001, -0.04), teto)
        wb = W(band, s, f); dentro = sum(1 for w in wb if g_dentro(w))
        if dentro == 0:
            folga = min(w[1] - t for w in W(bum, s, f) for t in [g_topo(w)] if t is not None and abs(t - topo) < 0.06)
            return dict(dentro=0, subida=s, frente=f, bumbum=folga, R=R, org=org, yq=yq)
    return dict(dentro=-1)

def pes(coxa, canela, pe, torn, joelho_y, chao):
    """Pé ao chão só com canela (≤ 12°) e ponta (≤ 33° abaixo do neutro); devolve (sobra m, canela°, ponta°, joelho°)."""
    melhor = None
    for cg in np.linspace(0, 12, 25):
        tz = joelho_y - canela * math.cos(math.radians(cg))
        for pf in np.linspace(0, 33, 34):
            sola = tz - torn; dedo = tz - torn * 0.4 - pe * math.sin(math.radians(pf))
            sobra = min(sola, dedo) - chao
            if melhor is None or abs(sobra) < abs(melhor[0]): melhor = (sobra, cg, pf, 90 - cg)
            if abs(sobra) <= 0.004: return melhor
    if melhor[0] > 0.008: return (joelho_y - canela - torn - chao, 0.0, 0.0, 90.0)   # pendurado natural (clipe)
    return melhor

def assento_no_corpo(P, caps, R, org, s, f):
    """Vértices do banco/cadeira dentro das cápsulas do corpo já posto."""
    n = 0
    loc = (P - org) @ R - np.array([0, s, f])
    perto = loc[(np.abs(loc[:, 0]) < 0.6) & (loc[:, 2] > -0.5) & (loc[:, 2] < 0.7)]
    for (p0, p1, r) in caps: n += int(dentro_capsula(perto, p0, p1, r).sum())
    return n

def ler_cadeira():
    g = json.load(open(os.path.join(CADEIRA, "cadeira.gltf"))); b = open(os.path.join(CADEIRA, "cadeira.bin"), "rb").read()
    def acc(i):
        a = g["accessors"][i]; bv = g["bufferViews"][a["bufferView"]]; off = bv.get("byteOffset", 0) + a.get("byteOffset", 0)
        n = {"SCALAR": 1, "VEC3": 3}[a["type"]]; ct = {5126: "f", 5123: "H", 5125: "I"}[a["componentType"]]
        sz = struct.calcsize(ct); st = bv.get("byteStride", sz * n)
        return np.array([struct.unpack_from("<" + ct * n, b, off + k * st) for k in range(a["count"])])
    for m in g["meshes"]:
        for p in m["primitives"]:
            if p.get("mode", 4) != 4: continue
            P = acc(p["attributes"]["POSITION"]); T = acc(p["indices"]).reshape(-1, 3).astype(int)
            # glTF é Y para cima; o nó pode ter giro/escala: usa a caixa (assento no meio, encosto mais alto)
            no = g["nodes"][0] if g.get("nodes") else {}
            if "rotation" in no:
                x, y, z, w = no["rotation"]; Rq = np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]]); P = P @ Rq.T
            if "scale" in no: P = P * np.array(no["scale"])
            return P, T
    return None, None

def main():
    linhas = []; res = {}
    lg = lugares()
    cache = {}
    tot = {c: dict(n=0, ok=0, pend=0, chao=0, sem=0, assento_no_corpo=0) for c in CORPOS}
    for L in lg:
        if L["nome"] not in cache:
            mb = malha_banco(L["nome"]); cache[L["nome"]] = (mb, PB.Grade(*mb) if mb else None)
        mb, g = cache[L["nome"]]
        if g is None: linhas.append(f"{L['nome']}#{L['k']}: malha não achada no disco"); continue
        Pm, Tm = mb
        cen = (Pm[Tm[:, 0]] + Pm[Tm[:, 1]] + Pm[Tm[:, 2]]) / 3
        sel = np.linalg.norm((cen - L["borda"])[:, [0, 2]], axis=1) < 1.1
        gl = PB.Grade(Pm, Tm[sel]) if sel.sum() > 0 else g
        dentro = lambda w: gl.dentro(w)
        topo = lambda w: gl.topo_abaixo(w, 0.30)
        for cn, (coxa, canela, pe, torn) in CORPOS.items():
            caps = capsulas(coxa, canela, pe, torn, baixo=0.10, assento_rel=L["topo"] - L["base"])
            r = busca(dentro, topo, caps, L["borda"], L["F"], L["topo"], L["base"])
            t = tot[cn]; t["n"] += 1
            if r["dentro"] != 0: t["sem"] += 1; linhas.append(f"{L['nome']}#{L['k']} giro {L['giro']:.0f}° {cn}: SEM SOLUÇÃO"); continue
            t["ok"] += 1
            jy = r["yq"] + r["subida"]                    # joelho na altura do quadril (coxa horizontal)
            sp = pes(coxa, canela, pe, torn, jy, 0.0)
            pend = sp[0] > 0.008
            if pend: t["pend"] += 1
            else: t["chao"] += 1
            nac = assento_no_corpo(mb[0], caps[0], r["R"], r["org"], r["subida"], r["frente"]); t["assento_no_corpo"] += nac > 0
            res.setdefault(cn, []).append((L, r, sp, nac))
            if L["nome"] in ("Banco_026", "Banco_025", "Banco_passeio_013", "Banco_bosque_01", "Banco_alameda_15") or nac > 0:
                linhas.append(f"{L['nome']}#{L['k']} giro {L['giro']:.0f}° {cn}: 0 vértices do corpo no banco, banco no corpo {nac} | subida {r['subida']*100:.1f} cm, frente {r['frente']*100:.0f} cm, bumbum {r['bumbum']*1000:.1f} mm | pés {'PENDURADO ' + format(sp[0]*1000,'.0f') + ' mm (natural)' if pend else 'no chão (sobra ' + format(sp[0]*1000,'.0f') + ' mm, canela ' + format(sp[1],'.0f') + '°, ponta ' + format(sp[2],'.0f') + '°, joelho ' + format(sp[3],'.0f') + '°)'}")
    # cadeira de plástico (malha aberta)
    P, T = ler_cadeira(); cad = []
    if P is not None:
        P = P - np.array([0, P[:, 1].min(), 0]); fd = FaceDeTras(P, T)
        cen = (P.min(0) + P.max(0)) / 2
        # assento = topo mais alto abaixo de 60 % da altura, na coluna do meio; frente = lado oposto ao encosto
        gch = PB.Grade(P, T)
        def alt(z): v, t = gch.consultar((cen[0], P[:, 1].max() * 0.6, z)); return t
        zs = np.linspace(P[:, 2].min(), P[:, 2].max(), 60); hs = [alt(z) for z in zs]; zas = [z for z, h in zip(zs, hs) if h > -np.inf]
        topo_c = float(np.median([h for h in hs if h > -np.inf])); enc_z = float(zs[np.argmax([h if h > -np.inf else -9 for h in hs])])
        Fz = 1.0 if enc_z < cen[2] else -1.0; borda_z = max(zas) if Fz > 0 else min(zas)
        cad.append(f"cadeira de plástico: {len(T)} triângulos, ABERTA ({PB.arestas_abertas(PB.soldar(P, T))[0]} arestas abertas), assento {topo_c:.3f} m, borda z {borda_z:.3f}")
        F = np.array([0, 0, Fz]); borda = np.array([cen[0], topo_c, borda_z])
        for cn, (coxa, canela, pe, torn) in CORPOS.items():
            caps = capsulas(coxa, canela, pe, torn, baixo=0.10, assento_rel=topo_c)
            dentro = lambda w: fd.atras(np.asarray(w, float), np.array([0, 1.0, 0])) or fd.atras(np.asarray(w, float), F)
            topo = lambda w: gch.topo_abaixo(w, 0.30)
            r = busca(dentro, topo, caps, borda, F, topo_c, 0.0)
            if r["dentro"] != 0: cad.append(f"   {cn}: SEM SOLUÇÃO"); continue
            sp = pes(coxa, canela, pe, torn, r["yq"] + r["subida"], 0.0); nac = assento_no_corpo(P, caps[0], r["R"], r["org"], r["subida"], r["frente"])
            cad.append(f"   {cn}: 0 vértices do corpo atrás de face da cadeira, cadeira no corpo {nac} | subida {r['subida']*100:.1f} cm, frente {r['frente']*100:.0f} cm, bumbum {r['bumbum']*1000:.1f} mm | pés {'PENDURADO ' + format(sp[0]*1000,'.0f') + ' mm' if sp[0] > 0.008 else 'no chão (sobra ' + format(sp[0]*1000,'.0f') + ' mm, ponta ' + format(sp[2],'.0f') + '°, joelho ' + format(sp[3],'.0f') + '°)'}")
    with open(os.path.join(AQUI, "prova_assentos.txt"), "w", encoding="utf-8") as w:
        w.write("P04 — prova sintética dos assentos (sem Unity; corpo de cápsulas com a perna medida; o corpo Genies real só no Play)\n")
        w.write(f"Lugares de banco: {len(lg)} ({sum(1 for L in lg if L['giro'] > 1)} em bancos girados)\n")
        for cn, t in tot.items():
            w.write(f"  {cn}: {t['n']} lugares | com solução (0 vértices) {t['ok']} | sem solução {t['sem']} | pés no chão {t['chao']} | pendurado {t['pend']} | banco dentro do corpo em {t['assento_no_corpo']}\n")
        w.write("\n".join(cad) + "\n\nDetalhe (bancos do pedido e qualquer caso ruim):\n" + "\n".join(linhas) + "\n")
    print(open(os.path.join(AQUI, "prova_assentos.txt"), encoding="utf-8").read()[:6000])

if __name__ == "__main__": main()
