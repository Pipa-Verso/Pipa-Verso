# BB (05/11/2026) — pega da foto DE PÉ: polpa do polegar na frente do papel, polpa do indicador atrás (pinça polpa-polpa,
# dedos esticados para cima). Médio, anelar e mínimo ficam esticados ATRÁS da foto (apoiando), nunca dobrando para dentro
# (dobrados para a palma eles atravessariam o papel, que fica à frente deles). Tudo medido na malha do adulto do jogo.
DEDOS4 = ("Index", "Middle", "Ring", "Pinky")
VT3 = [i for i, d in enumerate(DONO) if d == M_ + "HandThumb3"]
VI3 = [i for i, d in enumerate(DONO) if d == M_ + "HandIndex3"]
VTH = [i for i, d in enumerate(DONO) if d.startswith(M_ + "HandThumb")]
VIX = [i for i, d in enumerate(DONO) if d.startswith(M_ + "HandIndex")]
VMRP = [i for i, d in enumerate(DONO) if d.startswith(tuple(M_ + "Hand" + x for x in ("Middle", "Ring", "Pinky")))]

def por_dedos(f):
    """f = [i1, i2, i3, médio, anelar, mínimo, t1x, t1y, t1z, t2, t3] (graus)"""
    l = M_
    curvas = {"Index": (f[0], f[1], f[2]), "Middle": (f[3], f[3] * 1.1, f[3] * 0.6),
              "Ring": (f[4], f[4] * 1.1, f[4] * 0.6), "Pinky": (f[5], f[5] * 1.1, f[5] * 0.6)}
    for d, cv in curvas.items():
        for k, a in zip((1, 2, 3), cv):
            pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(a), 0, 0)
    for k, rot in ((1, (f[6], f[7], f[8])), (2, (f[9], 0, 0)), (3, (f[10], 0, 0))):
        pb = G.pose.bones[f"{l}HandThumb{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = tuple(math.radians(x) for x in rot)
    upd()

def palma():
    """normal da palma (para o lado do polegar/palmar) e direção da mão (punho → base do médio), no mundo"""
    h = P(M_ + "Hand"); a = P(M_ + "HandIndex1") - h; b = P(M_ + "HandPinky1") - h
    n = a.cross(b).normalized()
    if n.dot(P(M_ + "HandThumb2") - h) < 0: n = -n
    return n, (P(M_ + "HandMiddle1") - h).normalized()

def pinca_pe(pts=None):
    """par de pontos mais perto entre a pele da polpa do polegar e a do indicador → (centro, normal da foto = do indicador
    para o polegar, vão pele-pele, invasões, folgas dos outros dedos atrás)"""
    if pts is None: pts = malha_mundo()
    T = [pts[i] for i in VT3]; I = [pts[i] for i in VI3]
    best = None
    for t in T:
        for q in I:
            d = (t - q).length_squared
            if best is None or d < best[0]: best = (d, t, q)
    _, t, q = best; gap = (t - q).length; n = (t - q).normalized() if gap > 1e-6 else palma()[0]
    C = (t + q) * 0.5
    inv_t = sum(1 for i in VTH if (pts[i] - C).length < 0.015 and (pts[i] - C).dot(n) < 0.0002)
    inv_i = sum(1 for i in VIX if (pts[i] - C).length < 0.015 and (pts[i] - C).dot(n) > -0.0002)
    atras = [(pts[i] - C).dot(n) for i in VMRP]
    return dict(C=C, n=n, gap=gap, inv_t=inv_t, inv_i=inv_i, mrp_max=max(atras), t=t, q=q)

def nota_dedos(f, detalhe=False):
    por_dedos(f); r = pinca_pe(); pn, hd = palma()
    i3 = (Vector(G.matrix_world @ G.pose.bones[M_ + "HandIndex3"].tail) - P(M_ + "HandIndex3")).normalized()
    c_mao = abs(r["n"].dot(hd)); c_i3 = abs(r["n"].dot(i3)); c_pal = r["n"].dot(pn)
    nota = abs(r["gap"] - 0.0008) * 200 + max(0.0, c_mao - 0.50) * 2 + max(0.0, c_i3 - 0.50) * 2 + max(0.0, 0.5 - c_pal) * 2
    nota += (r["inv_t"] + r["inv_i"]) * 0.1 + max(0.0, r["mrp_max"] + 0.0008) * 50
    nota += sum(abs(x) for x in f[:6]) * 0.0004                       # dedos o mais esticados possível (naturais)
    if detalhe:
        return nota, dict(gap_mm=round(r["gap"] * 1000, 2), cos_mao=round(c_mao, 2), cos_i3=round(c_i3, 2), cos_palma=round(c_pal, 2),
                          invade=(r["inv_t"], r["inv_i"]), outros_dedos_atras_mm=round(-r["mrp_max"] * 1000, 1))
    return nota

# ---- método 2 (05/11): a foto é um PLANO apoiado nas polpas do indicador e do médio (atrás) e apertado pela polpa do
# polegar (na frente). n = normal da palma girada a1° (em volta do eixo lateral da mão) e a2° (em volta da direção da mão).
VI_D = [i for i, d in enumerate(DONO) if d in (M_ + "HandIndex3", M_ + "HandIndex2")]
VM_D = [i for i, d in enumerate(DONO) if d in (M_ + "HandMiddle3", M_ + "HandMiddle2")]
VI3_ = [i for i, d in enumerate(DONO) if d == M_ + "HandIndex3"]
VM3_ = [i for i, d in enumerate(DONO) if d == M_ + "HandMiddle3"]
VT23 = [i for i, d in enumerate(DONO) if d in (M_ + "HandThumb3", M_ + "HandThumb2")]
VRP = [i for i, d in enumerate(DONO) if d.startswith((M_ + "HandRing", M_ + "HandPinky"))]

def plano_pega(a1, a2, pts=None):
    if pts is None: pts = malha_mundo()
    pn, hd = palma(); lat = hd.cross(pn).normalized()
    n = (Quaternion(hd, math.radians(a2)) @ (Quaternion(lat, math.radians(a1)) @ pn)).normalized()
    dI = max(pts[i].dot(n) for i in VI3_); dM = max(pts[i].dot(n) for i in VM3_)
    b = max(max(pts[i].dot(n) for i in VI_D), max(pts[i].dot(n) for i in VM_D))     # costas do papel: a polpa mais à frente
    bRP = max(pts[i].dot(n) for i in VRP)
    t3 = [(pts[i].dot(n), i) for i in VT3]; t, it = min(t3)
    t2 = min(pts[i].dot(n) for i in VT23)
    pI = max(VI3_, key=lambda i: pts[i].dot(n)); pT = it
    lat_mm = ((pts[pT] - pts[pI]) - n * (pts[pT] - pts[pI]).dot(n)).length
    C = pts[pT] - n * ((t - b) * 0.5)
    return dict(n=n, b=b, dI=dI, dM=dM, bRP=bRP, t=t, t2=t2, lat=lat_mm, C=C, hd=hd, pn=pn)

def nota_dedos2(f, a, detalhe=False):
    por_dedos(f); r = plano_pega(a[0], a[1])
    gap = r["t"] - r["b"]
    nota = abs(gap - 0.0006) * 300                                  # papel (0,3 mm) entre as peles
    nota += max(0.0, r["b"] - r["dI"] - 0.0005) * 300               # a polpa do indicador é quem encosta atrás
    nota += max(0.0, r["b"] - r["dM"] - 0.003) * 100                # o médio encosta (até 3 mm)
    nota += max(0.0, r["bRP"] - r["b"] + 0.001) * 300               # anelar e mínimo atrás do papel (nunca atravessando)
    nota += max(0.0, r["t"] - r["t2"] + 0.0) * 300                  # o polegar inteiro na frente (o mais perto é a polpa)
    nota += max(0.0, r["lat"] - 0.012) * 50                         # o polegar aperta em frente ao indicador
    nota += max(0.0, abs(r["n"].dot(r["hd"])) - 0.35) * 2           # dedos deitados no papel (apontando para cima nele)
    nota += sum(abs(x) for x in f[:6]) * 0.0003
    if detalhe:
        return nota, dict(vao_mm=round(gap * 1000, 2), indicador_mm=round((r["b"] - r["dI"]) * 1000, 2), medio_mm=round((r["b"] - r["dM"]) * 1000, 2),
                          anelar_minimo_atras_mm=round((r["b"] - r["bRP"]) * 1000, 1), polegar2_mm=round((r["t2"] - r["t"]) * 1000, 2),
                          lat_mm=round(r["lat"] * 1000, 1), cos_mao=round(r["n"].dot(r["hd"]), 2))
    return nota

# ---- método 3 (05/11): como se segura uma foto de pé — a borda de baixo da foto fica na "forquilha" entre polegar e
# indicador: o que está ABAIXO da borda de baixo (base do polegar, palma) pode estar de qualquer lado; DENTRO da foto o polegar
# fica só na frente e os outros dedos só atrás (nada atravessa o papel).
CX, SOBE = 0.008, 0.014              # a pinça fica 8 mm para dentro da borda direita e 14 mm acima da borda de baixo
VH_ALL = [i for i, d in enumerate(DONO) if d.startswith(M_ + "Hand")]
EH_THUMB = [DONO[i].startswith(M_ + "HandThumb") for i in range(len(DONO))]

def quadro_pega(a, pts):
    """referencial da foto preso na mão: z = frente da imagem (lado do polegar), y = cima (ao longo dos dedos, girado a[2]°),
    origem = ponto da pinça no meio do papel. Devolve (M, r)."""
    pn, hd = palma(); lat = hd.cross(pn).normalized()
    n = (Quaternion(hd, math.radians(a[1])) @ (Quaternion(lat, math.radians(a[0])) @ pn)).normalized()
    dI = max(pts[i].dot(n) for i in VI_D); t, it = min((pts[i].dot(n), i) for i in VT3)
    pI = max(VI_D, key=lambda i: pts[i].dot(n))   # polpa OU lado (radial) do indicador, falange média/distal
    y = hd - n * hd.dot(n); y.normalize(); y = (Quaternion(n, math.radians(a[2])) @ y).normalized()
    x = y.cross(n).normalized()
    mid = (pts[it] + pts[pI]) * 0.5; C = mid + n * ((dI + t) * 0.5 - mid.dot(n))
    M = Matrix((x, y, n)).transposed().to_4x4(); M.translation = C
    lat_mm = ((pts[it] - pts[pI]) - n * (pts[it] - pts[pI]).dot(n)).length
    return M, dict(gap=t - dI, lat=lat_mm, cos_mao=n.dot(hd))

def atravessa(M, pts, tol=0.0002):
    """(polegar atrás do papel dentro da foto, outros atravessando para a frente, folga do médio atrás) no referencial M"""
    inv = M.inverted(); ruim_t = ruim_o = 0; med = 9.0
    for i in VH_ALL:
        q = inv @ pts[i]
        if -(W - CX) <= q.x <= CX and -SOBE <= q.y <= H - SOBE:
            if EH_THUMB[i]:
                if q.z < tol: ruim_t += 1
            elif q.z > -tol: ruim_o += 1
            if DONO[i] == M_ + "HandMiddle3": med = min(med, -q.z)
    return ruim_t, ruim_o, med

def nota3(x, detalhe=False):
    por_dedos(x[:11]); pts = malha_mundo(); M, r = quadro_pega(x[11:14], pts)
    rt, ro, med = atravessa(M, pts)
    nota = abs(r["gap"] - 0.0006) * 300 + (rt + ro) * 0.05 + max(0.0, r["lat"] - 0.012) * 50
    nota += max(0.0, abs(r["cos_mao"]) - 0.40) * 2 + max(0.0, med - 0.004) * 20 if med < 9 else 0.0
    nota += abs(x[13]) * 0.002 + sum(abs(v) for v in x[:6]) * 0.0003
    if detalhe:
        return nota, dict(vao_mm=round(r["gap"] * 1000, 2), lat_mm=round(r["lat"] * 1000, 1), cos_mao=round(r["cos_mao"], 2),
                          polegar_atras=rt, dedos_atravessando=ro, medio_atras_mm=round(med * 1000, 1))
    return nota
