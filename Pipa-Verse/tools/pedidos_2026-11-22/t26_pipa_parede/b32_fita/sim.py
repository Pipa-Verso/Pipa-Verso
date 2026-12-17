# -*- coding: utf-8 -*-
# T26 b32 — sim.py: simulador OFFLINE do POUSO GEOMÉTRICO da fita (regra (a) do PROVA.txt). Não toca no projeto; só lê e imprime.
#
#   python sim.py                      MODO LOG: lê rodada_b31_resultados/b31_log.txt. O log NÃO tem vértices da pele, rotação dos ossos
#                                      nem a posição dos ossos já assentados: sai só uma FAIXA (piso/teto) e a conta da corrente.
#   python sim.py --coleta ARQ         MODO COLETA: lê <nome>_b32_coleta.txt (gravado pelo patch de teste coleta_aplicar.py), refaz a pele
#                                      vértice a vértice (soma peso · (osso + R · escala · d)), mede como o teste mede e aplica a regra.
#   python sim.py --auto               gera uma coleta SINTÉTICA (dente de serra + parede ao lado) e roda o modo coleta: prova só que
#                                      as contas do simulador fecham; não prova nada sobre o jogo.
#
# REGRA SIMULADA (a mesma que o patch do jogo vai ter de implementar):
#   para cada osso da corrente com superfície embaixo a <= 0,3 m (raio para baixo), depois de a cadeia assentar:
#   1. DEITAR: gira o osso em volta do próprio trecho (osso -> osso seguinte) até a pele DELE (vértices em que ele é o osso de maior
#      peso) ter a menor altura possível sobre o plano do apoio;
#   2. POUSAR: move o osso pela normal do apoio até o vértice mais baixo DELE ficar a ALVO (3 mm) do plano; vértice fora da face
#      (além da borda: amostra vizinha sem superfície ou em outro nível) não conta — fita pendurada na beira é legítima;
#   3. FACE AO LADO: vértice dele a menos de ALVO de uma face lateral gravada -> o osso se afasta pela normal dela;
#   4. CORRENTE: o osso seguinte volta ao comprimento do trecho andando NO PLANO do apoio (desfaz o dente de serra sem esticar a pele);
#   repete (até 12 voltas) porque os vértices misturados dependem dos vizinhos. Osso sem superfície embaixo não é tocado.
import io, os, re, sys, math, random
AQUI = os.path.dirname(os.path.abspath(__file__))
ALVO = 0.003; LIMITE = 0.008; ALCANCE = 0.30; COPLANAR = 0.02; VOLTAS = 12


# ---------------------------------------------------------------- contas
def soma(a, b): return (a[0] + b[0], a[1] + b[1], a[2] + b[2])
def sub(a, b): return (a[0] - b[0], a[1] - b[1], a[2] - b[2])
def mul(a, s): return (a[0] * s, a[1] * s, a[2] * s)
def dot(a, b): return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]
def cruz(a, b): return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])
def norma(a): return math.sqrt(dot(a, a))
def unit(a): n = norma(a); return mul(a, 1.0 / n) if n > 1e-12 else (0.0, 0.0, 0.0)
def noplano(v, n): return sub(v, mul(n, dot(v, n)))


def qrot(q, v):
    u = (q[0], q[1], q[2]); t = mul(cruz(u, v), 2.0); return soma(soma(v, mul(t, q[3])), cruz(u, t))


def qmul(a, b):
    ax, ay, az, aw = a; bx, by, bz, bw = b
    return (aw * bx + ax * bw + ay * bz - az * by, aw * by - ax * bz + ay * bw + az * bx, aw * bz + ax * by - ay * bx + az * bw, aw * bw - ax * bx - ay * by - az * bz)


def qeixo(e, ang): s = math.sin(ang / 2.0); return (e[0] * s, e[1] * s, e[2] * s, math.cos(ang / 2.0))


# ---------------------------------------------------------------- leitura da coleta
def ler_coleta(arq):
    pele = {}; casos = {}
    for l in io.open(arq, encoding="utf-8", errors="replace"):
        c = l.rstrip("\r\n").split(";"); t = c[0]
        if t == "V":
            n = int(c[3]); inf = []
            for j in range(n):
                o = 4 + 5 * j; inf.append((int(c[o]), float(c[o + 1]), (float(c[o + 2]), float(c[o + 3]), float(c[o + 4]))))
            pele.setdefault(c[1], []).append(inf)
        elif t == "CASO": casos[(c[1], c[2])] = {"malha": c[3], "ossos": {}}
        elif t == "OSSO":
            f = [float(x) for x in c[5:22]]
            casos[(c[1], c[2])]["ossos"][int(c[3])] = dict(nome=c[4], p=tuple(f[0:3]), q=tuple(f[3:7]), s=tuple(f[7:10]), apoio=(tuple(f[11:14]), tuple(f[14:17])) if c[15] == "1" else None, am=[], lados=[], col=c[23] if len(c) > 23 else "")
        elif t == "AMOSTRA":
            f = [float(x) for x in c[5:8]] + [float(x) for x in c[9:15]]
            casos[(c[1], c[2])]["ossos"][int(c[3])]["am"].append(dict(o=tuple(f[0:3]), hit=c[8] == "1", p=tuple(f[3:6]), n=tuple(f[6:9])))
        elif t == "LADO":
            f = [float(x) for x in c[5:11]]
            casos[(c[1], c[2])]["ossos"][int(c[3])]["lados"].append((tuple(f[0:3]), tuple(f[3:6])))
    return pele, casos


class Cauda:
    """Uma malha de cauda num caso: ossos (pose), pele (influências) e, por osso da corrente, os vértices em que ele pesa mais."""
    def __init__(self, pele, caso):
        self.os = caso["ossos"]; self.inf = pele
        self.dono = {}
        for i, inf in enumerate(pele):
            b = max(inf, key=lambda x: x[1])[0]; self.dono.setdefault(b, []).append(i)
        cad = sorted((o["nome"], b) for b, o in self.os.items() if re.match(r"^c\d\d_\d\d$", o["nome"]))
        self.cadeias = {}
        for nome, b in cad: self.cadeias.setdefault(nome[:3], []).append(b)
        self.comp = {}
        for lst in self.cadeias.values():
            for a, b in zip(lst, lst[1:]): self.comp[(a, b)] = norma(sub(self.os[b]["p"], self.os[a]["p"]))

    def vert(self, i):
        r = (0.0, 0.0, 0.0)
        for b, w, d in self.inf[i]:
            o = self.os.get(b)
            if o is None: continue
            r = soma(r, mul(soma(o["p"], qrot(o["q"], (d[0] * o["s"][0], d[1] * o["s"][1], d[2] * o["s"][2]))), w))
        return r

    def solido(self, o, v):
        """O vértice v está sobre a face do apoio do osso o? (amostra mais perto no plano: bateu e está no mesmo nível)"""
        a, n = o["apoio"]
        if not o["am"]: return True
        m = min(o["am"], key=lambda s: norma(noplano(sub(s["o"], v), n)))
        return m["hit"] and abs(dot(n, sub(m["p"], a))) < COPLANAR

    def folga(self, b):
        """(menor altura dos vértices DELE sobre o plano do apoio, só sobre a face; maior altura; nº de vértices) ou None."""
        o = self.os[b]
        if o["apoio"] is None or b not in self.dono: return None
        a, n = o["apoio"]; mn = None; mx = None; k = 0
        for i in self.dono[b]:
            v = self.vert(i)
            if not self.solido(o, v): continue
            h = dot(n, sub(v, a)); k += 1
            mn = h if mn is None or h < mn else mn; mx = h if mx is None or h > mx else mx
        return (mn, mx, k) if k else None

    def lado(self, b):
        """Pior (menor) distância dos vértices DELE a uma face lateral gravada: (dist, normal) ou None."""
        o = self.os[b]; pior = None
        for pl, nl in o["lados"]:
            for i in self.dono.get(b, ()):
                d = dot(nl, sub(self.vert(i), pl))
                if d > -0.25 and (pior is None or d < pior[0]): pior = (d, nl)
        return pior

    def medir(self):
        """Como o teste: por osso com apoio, folga (mm) e penetração (mm) no plano do apoio e nas faces ao lado."""
        fol = []; pen = 0.0; sem = 0
        for lst in self.cadeias.values():
            for b in lst[1:]:
                f = self.folga(b)
                if f is None: sem += 1; continue
                fol.append(f[0]); pen = max(pen, -f[0])
                l = self.lado(b)
                if l is not None: pen = max(pen, -l[0])
        return fol, pen, sem

    def pousar(self):
        """Aplica a regra. Devolve (ossos pousados, voltas usadas)."""
        mexeu = set(); voltas = 0
        for lst in self.cadeias.values():   # 1. DEITAR (uma vez)
            for j in range(1, len(lst)):
                b = lst[j]; o = self.os[b]
                if self.folga(b) is None: continue
                e = unit(sub(self.os[lst[j + 1]]["p"], o["p"])) if j + 1 < len(lst) else unit(sub(o["p"], self.os[lst[j - 1]]["p"]))
                if norma(e) < 0.5: continue
                q0 = o["q"]; melhor = (None, q0)
                for g in range(0, 360, 10):
                    o["q"] = qmul(qeixo(e, math.radians(g)), q0); f = self.folga(b)
                    if f is not None and (melhor[0] is None or f[1] - f[0] < melhor[0] - 1e-5): melhor = (f[1] - f[0], o["q"])
                if melhor[1] != q0: mexeu.add(b)
                o["q"] = melhor[1]
        for volta in range(VOLTAS):
            maior = 0.0; voltas = volta + 1
            for lst in self.cadeias.values():
                for j in range(1, len(lst)):
                    b = lst[j]; o = self.os[b]; f = self.folga(b)
                    if f is None: continue
                    a, n = o["apoio"]; d = max(ALVO - f[0], -ALCANCE)   # 2. POUSAR
                    if abs(d) > 0.0003: o["p"] = soma(o["p"], mul(n, d)); maior = max(maior, abs(d)); mexeu.add(b)
                    l = self.lado(b)                                   # 3. FACE AO LADO
                    if l is not None and l[0] < ALVO: o["p"] = soma(o["p"], mul(l[1], ALVO - l[0])); maior = max(maior, ALVO - l[0]); mexeu.add(b)
                    if j + 1 < len(lst):                               # 4. CORRENTE: o seguinte volta ao comprimento, no plano
                        c = lst[j + 1]; oc = self.os[c]
                        if oc["apoio"] is None: continue
                        L = self.comp[(b, c)]; dv = sub(oc["p"], o["p"]); hn = dot(dv, n); dp = noplano(dv, n)
                        quer = math.sqrt(max(L * L - hn * hn, 0.0)); tem = norma(dp)
                        if tem > 1e-6 and abs(quer - tem) > 0.0005:
                            oc["p"] = soma(soma(o["p"], mul(n, hn)), mul(dp, quer / tem)); maior = max(maior, abs(quer - tem)); mexeu.add(c)
            if maior < 0.0005: break
        return len(mexeu), voltas

    def esticado(self):
        """Pior erro de comprimento de trecho (%), entre ossos com apoio."""
        pior = 0.0
        for (a, b), L in self.comp.items():
            if self.os[a]["apoio"] is None or self.os[b]["apoio"] is None or L < 1e-6: continue
            pior = max(pior, abs(norma(sub(self.os[b]["p"], self.os[a]["p"])) - L) / L * 100.0)
        return pior


def rodar_coleta(arq):
    pele, casos = ler_coleta(arq)
    if not pele or not casos: print("COLETA VAZIA ou sem as linhas V/CASO/OSSO: %s — nada simulado." % arq); return 2
    print("coleta: %s — %d malhas de pele (%d vértices), %d caudas em %d casos" % (arq, len(pele), sum(len(v) for v in pele.values()), len(casos), len({k[0] for k in casos})))
    T = dict(a_tot=0, a_ok=0, a_pen=0.0, d_tot=0, d_ok=0, d_pen=0.0, pous=0, est=0.0, sem=0, dentro_antes=0, dentro_depois=0)
    print("caso      malha        | ANTES apoio  <=8mm  dentro(mm) | DEPOIS apoio <=8mm dentro(mm) | pousados voltas esticado%")
    for (cid, si) in sorted(casos):
        c = casos[(cid, si)]
        if c["malha"] not in pele: continue
        cd = Cauda(pele[c["malha"]], c)
        if not cd.cadeias: continue
        f0, p0, sem = cd.medir(); n, voltas = cd.pousar(); f1, p1, _ = cd.medir(); est = cd.esticado()
        ok0 = sum(1 for x in f0 if 0 <= x <= LIMITE); ok1 = sum(1 for x in f1 if -0.0005 <= x <= LIMITE)
        print("%-9s %-12s | %5d %6d %10.1f | %5d %6d %10.1f | %6d %6d %8.1f" % (cid, c["malha"][:12], len(f0), ok0, p0 * 1000, len(f1), ok1, max(p1, 0.0) * 1000, n, voltas, est))
        T["a_tot"] += len(f0); T["a_ok"] += ok0; T["a_pen"] = max(T["a_pen"], p0); T["d_tot"] += len(f1); T["d_ok"] += ok1; T["d_pen"] = max(T["d_pen"], p1); T["pous"] += n; T["est"] = max(T["est"], est); T["sem"] += sem
    if not T["a_tot"]: print("nenhum osso com apoio embaixo na coleta."); return 2
    print("\nANTES  (pose gravada): %d ossos com apoio embaixo, %d a <= 8 mm = %.1f%%; pior DENTRO %.1f mm; %d sem superfície embaixo (fora da conta)" % (T["a_tot"], T["a_ok"], 100.0 * T["a_ok"] / T["a_tot"], max(T["a_pen"], 0) * 1000, T["sem"]))
    print("DEPOIS (regra do pouso): %d ossos com apoio embaixo, %d a <= 8 mm = %.1f%%; pior DENTRO %.1f mm; ossos mexidos pela regra %d; pior trecho esticado/encolhido %.1f%%" % (T["d_tot"], T["d_ok"], 100.0 * T["d_ok"] / max(1, T["d_tot"]), max(T["d_pen"], 0) * 1000, T["pous"], T["est"]))
    passa = T["d_tot"] and 100.0 * T["d_ok"] / T["d_tot"] >= 95.0 and T["d_pen"] <= 0.0005 and T["est"] <= 5.0
    print("PREVISÃO DO SIMULADOR: %s (critério: >= 95%% a <= 8 mm, 0 mm dentro dos planos gravados, trecho sem esticar mais de 5%%)" % ("PASSA" if passa else "NÃO PASSA"))
    print(NAO_COBRE); return 0 if passa else 1


NAO_COBRE = """O QUE O SIMULADOR NÃO COBRE:
  - colisor que não foi gravado: só existem o plano do apoio de cada osso, as amostras em volta dele e as faces ao lado gravadas;
    cada face é tratada como PLANO (sem fim) — quina, degrau entre amostras e objeto solto não aparecem;
  - a MALHA DESENHADA (o teste mede contra ela; aqui só colisor);
  - a dinâmica: vento, a corrente voltando a se mexer depois do pouso, a pipa sendo puxada, o tempo até assentar;
  - o custo por quadro (só o Unity mede);
  - se o código C# faz o que esta regra descreve (só a rodada no Play prova, pelos contadores do log)."""


# ---------------------------------------------------------------- modo log
def rodar_log(log=None):
    sys.path.insert(0, AQUI); import analise
    casos = analise.ler(log) if log else analise.ler()
    tot = sum(c["pouso"][0] for c in casos.values() if c["pouso"]); ok = sum(c["pouso"][1] for c in casos.values() if c["pouso"])
    print("MODO LOG (b31_log.txt): %d ossos com apoio embaixo; %d a <= 8 mm hoje (%.1f%%)" % (tot, ok, 100.0 * ok / tot))
    certo = borda = semlugar = 0; desc = []; alt = []; dentro_ok = 0
    for cid, c in casos.items():
        for k, o in c["ossos"].items():
            if o["tipo"] != "ALTO": continue
            viz = [c["ossos"].get(k - 1), c["ossos"].get(k + 1)]
            desc.append(o["pele"] - 3); alt.append(o["osso"] - o["pele"] + 3)
            if not o["cabe"]: semlugar += 1
            elif any(v is not None and v["tipo"] in ("PENDURADO", "PAREDE") for v in viz): borda += 1
            else: certo += 1
        if c["pior"] and c["pouso"]: dentro_ok += 1
    desc.sort(); alt.sort()
    print("  regra do pouso sobre os %d ALTOS: descida necessária mediana %d mm (máx %d); altura do osso depois de pousado mediana %d mm (máx %d)" % (len(desc), desc[len(desc) // 2], desc[-1], alt[len(alt) // 2], alt[-1]))
    print("  ALTOS com lugar e longe de borda/parede (a regra só precisa descer e deitar) ....... %d" % certo)
    print("  ALTOS vizinhos de osso PENDURADO ou de PAREDE (beira de laje, pé de parede) ......... %d  (o log não tem a face: incerto)" % borda)
    print("  ALTOS sem lugar (cabe=n: algo dentro da largura da fita) ........................... %d  (o log não diz em quê: incerto)" % semlugar)
    print("  dos %d 'a <= 8 mm' de hoje, até %d são o osso do PIOR ponto DENTRO do caso (folga 0 = dentro conta como assentado no b31)" % (ok, dentro_ok))
    piso = ok - dentro_ok + certo; teto = tot
    print("  FAIXA PREVISTA: piso %d/%d = %.1f%% (só os certos pousam; os incertos e os que estão dentro não) | teto %d/%d = 100%%" % (piso, tot, 100.0 * piso / tot, teto, tot))
    print("  => com os dados do log a previsão NÃO FECHA: o piso (%.1f%%) está abaixo de 95%% e o teto acima. Falta a coleta." % (100.0 * piso / tot))
    # corrente: o que a descida só na vertical faz com o comprimento dos trechos (pares de ossos ALTO seguidos)
    est = []
    for c in casos.values():
        for k, a in c["ossos"].items():
            b = c["ossos"].get(k + 1)
            if a["tipo"] != "ALTO" or b is None or b["tipo"] != "ALTO": continue
            d = norma(sub(a["p"], b["p"])); h = math.hypot(a["p"][0] - b["p"][0], a["p"][2] - b["p"][2])
            dy = (a["p"][1] - (a["pele"] - 3) / 1000.0) - (b["p"][1] - (b["pele"] - 3) / 1000.0)
            if d > 1e-6: est.append(100.0 * (math.hypot(h, dy) - d) / d)
    if est:
        est.sort()
        print("  CORRENTE, %d pares ALTO-ALTO, só descendo na vertical: comprimento do trecho muda mediana %.1f%%, pior encolhe %.1f%%, pior estica %.1f%%; fora de ±5%%: %d" % (len(est), est[len(est) // 2], est[0], est[-1], sum(1 for e in est if abs(e) > 5)))
        print("  => o pouso precisa do passo 4 (o osso seguinte anda NO PLANO até o comprimento do trecho); sem ele a pele encolhe/estica.")
    print("  PENETRAÇÃO PREVISTA contra o plano do apoio gravado: 0 mm por construção (o vértice mais baixo do trecho vai a 3 mm);")
    print("  contra qualquer outra face: NÃO PREVISÍVEL com o log (não há vértices, rotação, nem a face ao lado).")
    print("DADOS QUE FALTAM NO LOG: (1) vértices da pele por trecho (deslocamento no osso + pesos); (2) rotação e escala de cada osso;")
    print("  (3) posição e estado dos ossos a <= 8 mm (não têm linha — inclusive o c00_27 dos 88,8 mm); (4) plano do apoio em volta do osso")
    print("  (beira) e faces ao lado. O patch coleta_aplicar.py (só teste) grava os quatro em <nome>_b32_coleta.txt.")
    print(NAO_COBRE); return 1


# ---------------------------------------------------------------- coleta sintética (prova das contas do simulador)
def sintetica(arq):
    random.seed(32); out = []; nb = 13; hw = 0.15; L = 0.17
    out.append("PELE;sint;%d" % (nb * 8))
    for b in range(nb):
        for sx in (-1, 1):
            for sz in (-1, 1):
                for sy in (-1, 1):
                    d = (sx * hw, sy * 0.012, sz * L * 0.5); viz = b + (1 if sz > 0 else -1)
                    if 0 <= viz < nb: out.append("V;sint;%d;2;%d;0.75;%.4f;%.4f;%.4f;%d;0.25;%.4f;%.4f;%.4f" % (len(out), b, d[0], d[1], d[2], viz, d[0], d[1], d[2] - sz * L))
                    else: out.append("V;sint;%d;1;%d;1;%.4f;%.4f;%.4f" % (len(out), b, d[0], d[1], d[2]))
    out.append("CASO;sint_serra;0;sint;%d;0;0;0" % nb)
    for b in range(nb):
        y = 0.17 if b % 2 == 0 else 0.03; p = (0.0, y, b * 0.12); q = qeixo((0.0, 0.0, 1.0), math.radians(random.uniform(-80, 80)))
        out.append("OSSO;sint_serra;0;%d;c00_%02d;%.4f;%.4f;%.4f;%.6f;%.6f;%.6f;%.6f;1;1;1;1;0;0;%.4f;0;1;0;%.4f;chao" % ((b, b) + p + q + (p[2], y)))
        for j, (dx, dz) in enumerate(((0, 0), (0.15, 0), (-0.15, 0), (0, 0.15), (0, -0.15))):
            out.append("AMOSTRA;sint_serra;0;%d;%d;%.4f;0.05;%.4f;1;%.4f;0;%.4f;0;1;0" % (b, j, dx, p[2] + dz, dx, p[2] + dz))
        out.append("LADO;sint_serra;0;%d;0;0.1000;0.0100;%.4f;-1;0;0;0.10" % (b, p[2]))
    io.open(arq, "w", encoding="utf-8", newline="\n").write("\n".join(out) + "\n")


def main():
    a = sys.argv[1:]
    if a[:1] == ["--coleta"] and len(a) == 2: return rodar_coleta(a[1])
    if a[:1] == ["--auto"]:
        import tempfile
        arq = os.path.join(tempfile.mkdtemp(prefix="b32_sim_"), "sint_b32_coleta.txt"); sintetica(arq)
        print("COLETA SINTÉTICA (dente de serra 170/30 mm, fita torcida até 80°, parede a 100 mm de lado): prova só as contas do simulador.")
        return rodar_coleta(arq)
    if not a or (a[0] == "--log" and len(a) <= 2): return rodar_log(a[1] if len(a) == 2 else None)
    print(__doc__ or "uso: python sim.py [--log ARQ] | --coleta ARQ | --auto"); return 2


if __name__ == "__main__":
    sys.exit(main())
