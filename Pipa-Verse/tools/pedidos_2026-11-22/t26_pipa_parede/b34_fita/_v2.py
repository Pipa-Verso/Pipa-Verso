# -*- coding: utf-8 -*-
# T26 b34 — _v2.py: as mudanças da 1ª para a 2ª versão do sim2.py (registro do que mudou entre as iterações; já aplicado).
import io
s = io.open("sim2.py", encoding="utf-8").read()


def tr(a, b, n=1):
    global s
    assert s.count(a) == n, (s.count(a), a[:60]); s = s.replace(a, b)


# 1) chão: árvore k-d (rápido), mesma regra
tr('''        if len(self.p) == 0: return np.full(len(Q), np.nan)
        dx = Q[:, None, 0] - self.p[None, :, 0]; dz = Q[:, None, 2] - self.p[None, :, 2]
        d2 = dx * dx + dz * dz
        ny = np.where(np.abs(self.nm[:, 1]) > 0.2, self.nm[:, 1], 1.0)
        Y = self.p[None, :, 1] - (self.nm[None, :, 0] * dx + self.nm[None, :, 2] * dz) / ny[None, :]
        serve = self.hit[None, :] & (np.abs(self.nm[None, :, 1]) > 0.5) & (d2 < RAIO_AM * RAIO_AM) & (Y <= Q[:, None, 1] + TOL_CIMA)
        dh = np.where(serve, d2, np.inf); i = dh.argmin(axis=1); r = np.arange(len(Q)); g = Y[r, i]; perto = dh[r, i]
        falta = np.where(~self.hit[None, :], d2, np.inf).min(axis=1) if (~self.hit).any() else np.full(len(Q), np.inf)
        g[~np.isfinite(perto) | (falta < perto)] = np.nan
        return g
''', '''        if len(self.p) == 0: return np.full(len(Q), np.nan)
        k = min(16, len(self.p)); dist, ii = self.arv.query(Q[:, [0, 2]], k=k, distance_upper_bound=RAIO_AM)
        if k == 1: dist = dist[:, None]; ii = ii[:, None]
        fora = ~np.isfinite(dist); ii = np.where(fora, 0, ii)
        dx = Q[:, None, 0] - self.p[ii, 0]; dz = Q[:, None, 2] - self.p[ii, 2]; nm = self.nm[ii]
        ny = np.where(np.abs(nm[:, :, 1]) > 0.2, nm[:, :, 1], 1.0)
        Y = self.p[ii, 1] - (nm[:, :, 0] * dx + nm[:, :, 2] * dz) / ny
        serve = ~fora & self.hit[ii] & (np.abs(nm[:, :, 1]) > 0.5) & (Y <= Q[:, None, 1] + TOL_CIMA)
        dh = np.where(serve, dist, np.inf); i = dh.argmin(axis=1); r = np.arange(len(Q)); g = Y[r, i]; perto = dh[r, i]
        falta = np.where(~fora & ~self.hit[ii], dist, np.inf).min(axis=1)
        g[~np.isfinite(perto) | (falta < perto)] = np.nan
        return g
''')
tr("        self.nm[~self.hit] = (0, 1, 0)\n", '''        self.nm[~self.hit] = (0, 1, 0)
        from scipy.spatial import cKDTree
        self.arv = cKDTree(self.p[:, [0, 2]]) if len(self.p) else None
        hy = self.p[self.hit, 1] if len(self.p) else np.zeros(0)
        # caso "plano" = todas as amostras bateram, num mesmo nível (3 cm) e de normal para cima; senão há beira/degrau/rampa
        self.plano = len(hy) > 0 and bool(self.hit.all()) and float(hy.max() - hy.min()) < 0.03 and bool((np.abs(self.nm[:, 1]) > 0.98).all())
''')
# 2) alturas: começa da descida rígida de cada osso e amortece (Jacobi 0,5)
tr('''        n = len(self.cad); h = [0.02] * n; rolo = None; voltas = 0
        self.montar(h)
        if rolar: rolo = self.rolo_baixo(); self.montar(h, rolo)
''', '''        n = len(self.cad); h = [0.02] * n; rolo = None; voltas = 0
        self.montar(h)
        if rolar: rolo = self.rolo_baixo(); self.montar(h, rolo)
        for j in range(1, n):   # 1º palpite: a descida da pele rígida DELE abaixo do osso, na rotação que ele tem agora
            b = self.cad[j]; baixo = 0.0
            for m, ids in ((0, self.vLinha[b]),) + (((1, self.vLaco[b]),) if quem == "pele" else ()):
                M = self.malhas[m]
                if len(ids) == 0: continue
                col = (M.idx[ids] == b).argmax(axis=1); D = M.d[ids, col] * self.S[b]; baixo = max(baixo, float(-(self.R[b] @ D.T)[1].min()))
            h[j] = baixo + ALVO
        self.montar(h, rolo)
''')
tr("d = ALVO - f; h[j] = min(max(h[j] + d * (0.9 if volta < 20 else 0.5), -0.05), ALCANCE); maior = max(maior, abs(d))", "d = ALVO - f; h[j] = min(max(h[j] + d * 0.5, -0.05), ALCANCE); maior = max(maior, abs(d))")
tr("            if rolar and volta in (2, 6): rolo = self.rolo_baixo(); self.montar(h, rolo)\n", "")
tr("VOLTAS = 30; FIM = 0.0002", "VOLTAS = 24; FIM = 0.0003")
# 3) regras finais
tr('''    ("R5", "R2 + MODELO papel mole com a linha no chão (R3 com giro por osso)", lambda c: c.pousar("linha", True), True),\n''', "")
# 4) calibração e separação plano x beira
tr('''    resumo = []
''', '''    real = {}
    try:
        for l in io.open(os.path.join(os.path.dirname(arq), "b33c_casos.csv"), encoding="utf-8", errors="replace"):
            c = l.split(";")
            if len(c) > 12 and c[0] != "id": real[c[0]] = float(c[12])
    except IOError: pass
    planos = [c.nome for c in cs if c.chao.plano]
    P("\\nCASOS PLANOS (todas as amostras num nível só, sem amostra vazia): %d — %s" % (len(planos), " ".join(planos)))
    P("CASOS COM BEIRA/DEGRAU/RAMPA ou sem amostras: %s  (aqui o chão gravado tem resolução de 9 cm: 'dentro' perto da beira NÃO é confiável)" % " ".join(c.nome for c in cs if not c.chao.plano))
    resumo = []
''')
tr('''            for k in ("nA", "ok", "okP", "dentro", "sem"): T[k] += r[k]
''', '''            if sig == "R0" and c.nome in real: P("          ^ calibração: o teste de verdade mediu neste caso (jogo original, mesma rodada da coleta) cauda dentro %.0f mm" % real[c.nome])
            if c.chao.plano:
                for k in ("nA", "ok", "okP", "dentro"): TP[k] += r[k]
                TP["pen"] = max(TP["pen"], r["pen"], r["penLod"])
            for k in ("nA", "ok", "okP", "dentro", "sem"): T[k] += r[k]
''')
tr("T = dict(nA=0, ok=0, okP=0, dentro=0, sem=0, pen=0.0,", "TP = dict(nA=0, ok=0, okP=0, dentro=0, pen=0.0); T = dict(nA=0, ok=0, okP=0, dentro=0, sem=0, pen=0.0,")
tr('''        P("VEREDITO %s: pelo teste''', '''        P("  só os CASOS PLANOS: ossos com chão %d; conta A (linha) %.1f%%; conta A-pele %.1f%%; DENTRO %d; dentro máx %.1f mm" % (TP["nA"], 100.0 * TP["ok"] / max(1, TP["nA"]), 100.0 * TP["okP"] / max(1, TP["nA"]), TP["dentro"], TP["pen"] * 1000))
        P("VEREDITO %s: pelo teste''')
tr('''resumo.append((sig, desc, T["nA"], pa, pp, pen * 1000, T["comp"] * 100, T["piorF"] * 1000, T["alt"] * 1000, passaA, passaP, T["amass"] * 1000 if amassar else None))''',
   '''resumo.append((sig, desc, T["nA"], pa, pp, pen * 1000, T["comp"] * 100, T["piorF"] * 1000, T["alt"] * 1000, passaA, passaP, T["amass"] * 1000 if amassar else None, TP["nA"], 100.0 * TP["ok"] / max(1, TP["nA"]), 100.0 * TP["okP"] / max(1, TP["nA"]), TP["pen"] * 1000))''')
tr('''        P("%-5s | %4d | %6.1f | %6.1f | %6.1f | %6.2f | %5.0f | %5.0f | %-9s | %-9s | %s   %s" % (r[0], r[2], r[3], r[4], r[5], r[6], r[7], r[8], "PASSA" if r[9] else "NÃO PASSA", "PASSA" if r[10] else "NÃO PASSA", "-" if r[11] is None else "%.0f" % r[11], r[1]))''',
   '''        P("%-5s | %4d | %6.1f | %6.1f | %6.1f | %6.2f | %5.0f | %5.0f | %-9s | %-9s | %s | planos: %d ossos, A %.1f%%, A-pele %.1f%%, dentro %.1f mm |  %s" % (r[0], r[2], r[3], r[4], r[5], r[6], r[7], r[8], "PASSA" if r[9] else "NÃO PASSA", "PASSA" if r[10] else "NÃO PASSA", "-" if r[11] is None else "%.0f" % r[11], r[12], r[13], r[14], r[15], r[1]))''')
io.open("sim2.py", "w", encoding="utf-8", newline="\n").write(s)
print("sim2.py: 2ª versão gravada")
