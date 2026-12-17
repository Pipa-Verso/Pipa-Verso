p = "bmx_manobras.py"; s = open(p, encoding="utf-8").read()


def rep(a, b):
    global s
    assert a in s, a[:90]
    s = s.replace(a, b, 1)


rep('''            for a in range(-40, 41, 10):''', '''            for a in (range(-70, 71, 10) if RT.get("GIRO_SEMPRE") else range(-40, 41, 10)):''')
rep('''    LOG.append("giro da mão na manopla (°): "''', '''    # quadros sem busca (laço de 4 em 4): interpola entre os vizinhos calculados
    for l in ("Left", "Right"):
        ks = sorted(i for (i, l2) in GIRO_MAO if l2 == l)
        if not ks: continue
        for i in range(N):
            if (i, l) in GIRO_MAO or peso("MAO", l, i) > 0.5: continue
            a_ = max([k for k in ks if k < i], default=None); b_ = min([k for k in ks if k > i], default=None)
            if a_ is None: GIRO_MAO[(i, l)] = GIRO_MAO[(b_, l)]
            elif b_ is None: GIRO_MAO[(i, l)] = GIRO_MAO[(a_, l)]
            else: GIRO_MAO[(i, l)] = GIRO_MAO[(a_, l)] + (GIRO_MAO[(b_, l)] - GIRO_MAO[(a_, l)]) * (i - a_) / (b_ - a_)
    LOG.append("giro da mão na manopla (°): "''')
# pé no apoio: ajusta nos dois sentidos (entra = sobe 3 mm; folga > 2 mm = desce) até encostar
rep('''            for _ in range(15):
                hb = BVHTree.FromPolygons(_malha(), POLY_PE[l])
                if not hb.overlap(bp): break
                APOIO_EXTRA[(f, l)] = APOIO_EXTRA.get((f, l), 0.0) + 0.003''', '''            for _ in range(18):
                vs_ = _malha(); hb = BVHTree.FromPolygons(vs_, POLY_PE[l])
                if hb.overlap(bp): APOIO_EXTRA[(f, l)] = APOIO_EXTRA.get((f, l), 0.0) + 0.002
                else:
                    dmin_ = min((bp.find_nearest(vs_[i])[3] or 9.0) for i in VPE_ALL[l])
                    if dmin_ <= 0.002: break
                    APOIO_EXTRA[(f, l)] = APOIO_EXTRA.get((f, l), 0.0) - min(dmin_ - 0.001, 0.006)''')
rep('''APOIO_FIXO = False''', '''APOIO_FIXO = False
VPE_ALL = {l: sorted(set(v for p_ in POLY_PE[l] for v in p_)) for l in ("Left", "Right")}''')
open(p, "w", encoding="utf-8").write(s)
print("ok")
