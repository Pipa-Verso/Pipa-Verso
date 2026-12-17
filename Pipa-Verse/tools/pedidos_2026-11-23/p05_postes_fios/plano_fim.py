
# ---------- iteração: pontas no isolador (C), cabo colado em poste COM rede passa a prender nele (D), poste de luz afastado (E)
antes = medir_pontas(cabos)   # depois de A/B (só para referência)
ctrl = [dict() for _ in cabos]
def deformar(c, cc):
    if not cc: return c["W"]
    xs = sorted(cc); vs = [cc[s] for s in xs]
    if xs[0] > 0.0: xs = [0.0] + xs; vs = [np.zeros(3)] + vs
    if xs[-1] < 1.0: xs = xs + [1.0]; vs = vs + [np.zeros(3)]
    s = np.clip(s_de(c, c["W"]), 0, 1)
    return c["W"] + np.stack([np.interp(s, xs, [v[i] for v in vs]) for i in range(3)], 1)
def atual():
    out = []
    for ci, c in enumerate(cabos):
        W2 = deformar(c, ctrl[ci]); out.append(dict(c, W=W2, a=W2[np.argmin(np.abs(s_de(c, W2)))] if False else None))
        a, b, L = pontas(W2); out[-1]["a"], out[-1]["b"] = a, b
    return out
def soma(ci, s, dv):
    s = round(float(s), 4); ctrl[ci][s] = ctrl[ci].get(s, np.zeros(3)) + dv
def toca_fixacao(k, W):
    "menor distância do cabo (pontos W) à fixação do poste k"
    if k in fxd: return float(cKDTree(W).query(fxd[k])[0].min())
    sub = W[np.linalg.norm(W[:, [0, 2]] - postes[k]["o"][[0, 2]], axis=1) < 2.0]
    if not len(sub): return 9e9
    return min(fixacao(k, p)[1] for p in sub[:: max(1, len(sub) // 40)])
rt = None
movE, pend, acoes = [], [], collections.Counter()
LUZ_FOLGA = 0.85
for it in range(4):
    cs = atual(); mud = 0
    # C) pontas
    for r in medir_pontas(cs):
        if 0.05 < r["d"] < 3.0:
            c = cabos[r["ci"]]; s = r["s"]; soma(r["ci"], s, r["q"] - r["e"]); mud += 1
    cs = atual()
    presos_de = collections.defaultdict(set)
    for r in medir_pontas(cs):
        if r["d"] < 3.0: presos_de[r["ci"]].add(r["poste"])
    com_rede = set(p for v in presos_de.values() for p in v)
    # D/E
    precisa = collections.defaultdict(list)   # poste de luz -> pontos de cabo perto
    for ci, c in enumerate(cs):
        W = c["W"][:: max(1, len(c["W"]) // 400)]
        for kk, lst in enumerate(kdp.query_ball_point(W[:, [0, 2]], 1.2)):
            for j in lst:
                k = chaves[j]
                if k in presos_de[ci]: continue
                v = postes[k]; y0 = v["o"][1]; ytop = max(P[:, 1].max() for _, P, _ in v["partes"])
                if not (y0 + 0.5 < W[kk, 1] < ytop + 0.3): continue
                d = float(np.linalg.norm(W[kk, [0, 2]] - v["o"][[0, 2]]))
                if k in com_rede:
                    if d < 0.6 and toca_fixacao(k, c["W"]) > 0.06:
                        s = float(np.clip(s_de(cabos[ci], W[kk]), 0.03, 0.97)); q, dq = fixacao(k, W[kk])
                        if q is not None: soma(ci, s, q - W[kk]); acoes["D_prender"] += 1; mud += 1; presos_de[ci].add(k)
                elif d < LUZ_FOLGA: precisa[k].append(W[kk])
    # E) afastar poste de luz: menor deslocamento que deixa TODOS os cabos a >= 0,85 m, sem rua nem prédio
    for k, pts in precisa.items():
        v = postes[k]; o2 = v["o"][[0, 2]]; P2 = np.array(pts)[:, [0, 2]]; dc = dist_faixa(o2); best = None
        for r in np.arange(0.1, 2.51, 0.05):
            for ang in np.linspace(0, 2 * np.pi, 48, endpoint=False):
                novo = o2 + r * np.array([np.cos(ang), np.sin(ang)])
                if np.linalg.norm(P2 - novo, axis=1).min() < LUZ_FOLGA: continue
                # todos os cabos perto do lugar novo também
                ok = True
                for c in cs:
                    if np.linalg.norm(((c["a"] + c["b"]) / 2)[[0, 2]] - novo) > c["L"] / 2 + 3: continue
                    W = c["W"]; m = np.linalg.norm(W[:, [0, 2]] - novo, axis=1) < LUZ_FOLGA
                    if (m & (W[:, 1] > v["o"][1] + 0.5)).any(): ok = False; break
                if not ok: continue
                df = dist_faixa(novo)
                if not (df >= 2.3 or df >= dc - 0.01): continue
                if em_predio(novo, v["o"][1]): continue
                if np.linalg.norm(PO2 - novo, axis=1).min() < 0.6 if (PO2 := np.array([postes[q]["o"][[0, 2]] for q in chaves if q != k and np.linalg.norm(postes[q]["o"][[0, 2]] - o2) < 4])).size else False: continue
                best = novo; break
            if best is not None: break
        if best is None: pend.append(dict(poste=v["nome"], cena=v["cena"], faixa=round(dc, 2))); continue
        dd = np.array([best[0] - o2[0], 0, best[1] - o2[1]])
        ja = [m for m in movE if m["poste"] == v["nome"] and m["cena"] == v["cena"]]
        if ja: ja[0]["para"] = (v["o"] + dd).round(3).tolist(); ja[0]["desl"] = round(float(np.linalg.norm(np.array(ja[0]["para"]) - np.array(ja[0]["de"]))), 3)
        else: movE.append(dict(tipo="E_afastar_luz", poste=v["nome"], cena=v["cena"], cam=v.get("cam"), de=v["o"].round(3).tolist(), para=(v["o"] + dd).round(3).tolist(), desl=round(float(np.linalg.norm(dd)), 3), faixa_antes=round(dc, 2), faixa_depois=round(dist_faixa(best), 2)))
        mover(v, dd); acoes["E_afastar"] += 1; mud += 1
    montar()
    print("rodada", it, "mudanças", mud, dict(acoes));
    if mud == 0: break
cab2 = atual()
depois = medir_pontas(cab2)
# colados depois: cabo a < 0,6 m de poste com rede sem tocar a fixação, ou a < 0,8 m de poste de luz
presos_de = collections.defaultdict(set)
for r in depois:
    if r["d"] < 3.0: presos_de[r["ci"]].add(r["poste"])
com_rede = set(p for v in presos_de.values() for p in v); pd = []
for ci, c in enumerate(cab2):
    W = c["W"][:: max(1, len(c["W"]) // 400)]; vistos = set()
    for kk, lst in enumerate(kdp.query_ball_point(W[:, [0, 2]], 0.8)):
        for j in lst:
            k = chaves[j]
            if k in presos_de[ci] or k in vistos: continue
            v = postes[k]; y0 = v["o"][1]; ytop = max(P[:, 1].max() for _, P, _ in v["partes"])
            if not (y0 + 0.5 < W[kk, 1] < ytop + 0.3): continue
            d = float(np.linalg.norm(W[kk, [0, 2]] - v["o"][[0, 2]]))
            if k in com_rede and (d >= 0.6 or toca_fixacao(k, c["W"]) <= 0.06): continue
            vistos.add(k); pd.append((c["rf"], c["nome"], k, round(d, 2)))
def resumo(rs, fam):
    d = np.array([r["d"] for r in rs if familia(cabos[r["ci"]]["rf"]) == fam])
    return dict(pontas=int(len(d)), p50=round(float(np.median(d)), 3), max=round(float(d.max()), 3), acima_5cm=int((d > 0.05).sum()), acima_30cm=int((d > 0.3).sum()))
plano = dict(movimentos=movs + movE, pendentes=pend,
             deformacoes=[dict(cabo=cabos[ci]["nome"], raiz=cabos[ci]["rf"], cena=cabos[ci]["cena"], cam=cabos[ci]["cam"], a=cabos[ci]["a"].round(3).tolist(), b=cabos[ci]["b"].round(3).tolist(), o12g=cabos[ci]["o12g"],
                               ctrl=[[float(s), [round(float(x), 4) for x in ctrl[ci][s]]] for s in sorted(ctrl[ci])]) for ci in range(len(cabos)) if ctrl[ci]],
             o12g_cabos=sorted(O12G_CABOS))
json.dump(plano, open("plano.json", "w"), indent=0)
rel = dict(antes={f: resumo(antes_real, f) for f in ("RE", "LajeNova", "Vila")}, depois={f: resumo(depois, f) for f in ("RE", "LajeNova", "Vila")},
           colados_antes=len(set((p["ci"], p["poste"]) for p in passa_antes)), acoes=dict(acoes), pendentes=len(pend), colados_depois=len(pd),
           postes_A_comcaixa=sum(1 for m in movs if m["tipo"] == "A_comcaixa"), postes_B_o12g=sum(1 for m in movs if m["tipo"] == "B_o12g_volta"), postes_E_luz=len(movE),
           cabos_deformados=sum(1 for x in ctrl if x))
json.dump(dict(rel, colados_depois_lista=pd, pendentes_lista=pend), open("plano_resumo.json", "w"), indent=1, default=str)
print(json.dumps(rel, indent=1)); print("pendentes:", pend); print("colados depois:", pd)
