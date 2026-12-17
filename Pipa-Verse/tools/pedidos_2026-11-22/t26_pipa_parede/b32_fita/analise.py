# -*- coding: utf-8 -*-
# T26 b32 — analise.py: lê rodada_b31_resultados/b31_log.txt (só leitura) e classifica, osso a osso, por que a pele ficou alta
# com o raio medido do b31. Uso: python analise.py [caminho do b31_log.txt]   -> imprime; não grava nada.
import re, sys, io, os, statistics as st
AQUI = os.path.dirname(os.path.abspath(__file__))
LOG = sys.argv[1] if len(sys.argv) > 1 else os.path.join(AQUI, "..", "..", "rodada_b31_resultados", "b31_log.txt")
RE_ALTO = re.compile(r"^\s+(\S+) b31 (ALTO|PAREDE) c(\d+)_(\d+) p=\(([-\d.]+),([-\d.]+),([-\d.]+)\) pele a (\d+) mm; osso a (\d+) mm do apoio \(n y ([-\d.]+)\); raio usado (-?\d+) medido (-?\d+) largo (-?\d+) fino (-?\d+); (FINO|LARGO)/(deitada|de-pé); cabe=(.) levanta=(.) bloq=([-\d.]+)s semApoio=([-\d.]+)s")
RE_PEND = re.compile(r"^\s+(\S+) b31 PENDURADO c(\d+)_(\d+) p=\(([-\d.]+),([-\d.]+),([-\d.]+)\).*pele a (\d+) mm")
RE_FOLGA = re.compile(r"^\s+(\S+): folga no pouso por trecho \(mm\): (.*)$")
RE_POUSO = re.compile(r"^\s+(\S+) b31 pouso: (\d+) ossos com apoio.*?, (\d+) deles com a pele.*?(\d+) altos; (\d+) pendurados.*?; (\d+) encostados.*MEDIDO na pele: (\d+)")
RE_PIOR = re.compile(r"^\s+pior da cauda (\S+): \S+ vértice \(([-\d.]+),([-\d.]+),([-\d.]+)\) a ([\d,]+) m do osso c(\d+)_(\d+).*? bateu (\S+) n=\(([-\d.]+),([-\d.]+),([-\d.]+)\) pt=\(([-\d.]+),([-\d.]+),([-\d.]+)\)")


def _caso(casos, nome): return casos.setdefault(nome, {"folga": [], "ossos": {}, "pouso": None, "pior": None})


def ler(log=LOG):
    """Devolve {caso: {"folga": [mm por trecho], "ossos": {k: dict}, "pouso": (apoio, ok, altos, pend, parede, medidos), "pior": dict}}."""
    casos = {}
    for l in io.open(log, encoding="utf-8", errors="replace"):
        m = RE_FOLGA.match(l)
        if m: _caso(casos, m.group(1))["folga"] = [int(x) for x in m.group(2).split()]; continue
        m = RE_ALTO.match(l)
        if m:
            g = m.groups()
            _caso(casos, g[0])["ossos"][int(g[3])] = dict(tipo=g[1], p=(float(g[4]), float(g[5]), float(g[6])), pele=int(g[7]), osso=int(g[8]), ny=float(g[9]), uso=int(g[10]), med=int(g[11]),
                                                         largo=int(g[12]), fino=int(g[13]), raio=g[14], ori=g[15], cabe=g[16] == "s", levanta=g[17] == "s", bloq=float(g[18]), sem=float(g[19]))
            continue
        m = RE_PEND.match(l)
        if m:
            g = m.groups(); _caso(casos, g[0])["ossos"][int(g[2])] = dict(tipo="PENDURADO", p=(float(g[3]), float(g[4]), float(g[5])), pele=int(g[6])); continue
        m = RE_POUSO.match(l)
        if m: _caso(casos, m.group(1))["pouso"] = tuple(int(x) for x in m.groups()[1:]); continue
        m = RE_PIOR.match(l)
        if m:
            g = m.groups()
            _caso(casos, g[0])["pior"] = dict(v=(float(g[1]), float(g[2]), float(g[3])), dist=float(g[4].replace(",", ".")), osso=int(g[6]), colisor=g[7],
                                             n=(float(g[8]), float(g[9]), float(g[10])), pt=(float(g[11]), float(g[12]), float(g[13])))
    return casos


def classe(o):
    """Por que o osso ALTO está alto (ordem das perguntas = ordem das causas)."""
    if o["med"] <= 0: return "A sem raio medido (raio do b19: largo/fino fixo)"
    if o["osso"] > o["uso"] + 8: return "B osso NO AR: mais de 8 mm acima do próprio raio (a corrente segura)"
    if o["med"] >= o["largo"] - 2: return "C raio medido = LARGO (teto): osso apoiado nele"
    return "D raio medido < largo, osso apoiado nele, pele do trecho longe"


def main():
    casos = ler(); altos = [(c, k, o) for c in sorted(casos) for k, o in sorted(casos[c]["ossos"].items()) if o["tipo"] == "ALTO"]
    cont = lambda t: sum(1 for c in casos.values() for o in c["ossos"].values() if o["tipo"] == t)
    print("b31_log: %d casos, %d linhas ALTO, %d PAREDE, %d PENDURADO" % (len(casos), len(altos), cont("PAREDE"), cont("PENDURADO")))
    tot = sum(c["pouso"][0] for c in casos.values() if c["pouso"]); ok = sum(c["pouso"][1] for c in casos.values() if c["pouso"])
    print("conta A do log: %d com apoio embaixo, %d a <= 8 mm (%.1f%%), %d altos" % (tot, ok, 100.0 * ok / tot, tot - ok))
    grupos = {}
    for c, k, o in altos: grupos.setdefault(classe(o), []).append((c, k, o))
    print("\n1. CLASSES DOS ALTOS (n; medianas em mm)")
    for nome in sorted(grupos):
        g = [o for _, _, o in grupos[nome]]; md = lambda campo: st.median(o[campo] for o in g)
        print("  %-68s %3d  pele %3.0f  osso-apoio %3.0f  raio usado %3.0f  medido %3.0f  largo %3.0f  fino %3.0f" % (nome, len(g), md("pele"), md("osso"), md("uso"), md("med"), md("largo"), md("fino")))
    med = [o for _, _, o in altos if o["med"] > 0]
    auto = [o for o in med if abs(o["med"] - o["osso"]) <= 3]
    print("\n2. O RAIO MEDIDO SE CONFIRMA SOZINHO: dos %d altos com raio medido, %d (%.0f%%) têm medido = altura do osso (±3 mm)" % (len(med), len(auto), 100.0 * len(auto) / max(1, len(med))))
    if auto:
        print("   neles: medido mediana %.0f mm (mín %d, máx %d); pele DO TRECHO (conta do teste) mediana %.0f mm." % (st.median(o["med"] for o in auto), min(o["med"] for o in auto), max(o["med"] for o in auto), st.median(o["pele"] for o in auto)))
        print("   raio = altura do osso - sobra + 4 mm  =>  sobra (vértice mais baixo da lista do osso) mediana %.0f mm: a medida viu um vértice" % st.median(o["osso"] - o["med"] + 4 for o in auto))
        print("   a ~4 mm do apoio enquanto a pele do trecho está a %.0f mm. O vértice mais baixo da lista (peso > 1%%) é puxado por um vizinho baixo." % st.median(o["pele"] for o in auto))
    serra = viz = dois = 0
    for c, k, o in altos:
        f = casos[c]["folga"]
        if 0 < k < len(f) - 1:
            viz += 1; a, b = f[k - 1] <= 8, f[k + 1] <= 8
            if a or b: serra += 1
            if a and b: dois += 1
    print("\n3. DENTE DE SERRA (folga por trecho do teste): %d dos %d altos com dois vizinhos têm um vizinho a <= 8 mm; %d têm OS DOIS" % (serra, viz, dois))
    L = []; comp = []
    for c in casos.values():
        os_ = c["ossos"]
        for k in os_:
            if k + 1 in os_:
                a, b = os_[k]["p"], os_[k + 1]["p"]; d = sum((a[i] - b[i]) ** 2 for i in range(3)) ** 0.5; L.append(d)
                if os_[k]["tipo"] == "ALTO" and os_[k + 1]["tipo"] == "ALTO": comp.append((d, ((a[0] - b[0]) ** 2 + (a[2] - b[2]) ** 2) ** 0.5))
    print("\n4. TRECHOS entre ossos listados seguidos: %d; comprimento mediana %.3f m (mín %.3f, máx %.3f; posições do log têm 2 casas)" % (len(L), st.median(L), min(L), max(L)))
    if comp:
        enc = [100.0 * (1 - h / d) for d, h in comp if d > 1e-6]
        print("   pares ALTO-ALTO: %d; se os dois descem só na vertical o trecho encurta: mediana %.1f%%, pior %.1f%%, acima de 5%%: %d" % (len(comp), st.median(enc), max(enc), sum(1 for e in enc if e > 5)))
    testes = (("FINO", lambda o: o["raio"] == "FINO"), ("LARGO", lambda o: o["raio"] == "LARGO"), ("de-pé", lambda o: o["ori"] == "de-pé"), ("cabe=n", lambda o: not o["cabe"]), ("levanta=s", lambda o: o["levanta"]), ("bloqueio>0", lambda o: o["bloq"] > 0))
    print("\n5. ESTADO DOS ALTOS: " + ", ".join("%s %d" % (n, sum(1 for _, _, o in altos if f(o))) for n, f in testes))
    print("\n6. POR CASO: apoio / <=8 / altos / pendurados / parede / medidos | classes A B C D | pior ponto dentro")
    for c in sorted(casos):
        if not casos[c]["pouso"]: continue
        cl = [classe(o)[0] for o in casos[c]["ossos"].values() if o["tipo"] == "ALTO"]; pi = casos[c]["pior"]; txt = ""
        if pi:
            prof = sum((pi["pt"][i] - pi["v"][i]) * pi["n"][i] for i in range(3)) * 1000.0; k = pi["osso"]; f = casos[c]["folga"]
            viz_ = " ".join("c%02d=%s" % (j, ("%d/%s" % (casos[c]["ossos"][j].get("osso", -1), casos[c]["ossos"][j]["tipo"])) if j in casos[c]["ossos"] else "a<=8(sem linha)") for j in (k - 1, k, k + 1) if 0 <= j < len(f))
            txt = "vértice %.0f mm dentro (pela normal), a %.2f m do osso c%02d, %s; vizinhos (osso-apoio mm/tipo): %s; folga trecho %d = %d mm" % (prof, pi["dist"], k, pi["colisor"].split("/")[-1][:40], viz_, k, f[k] if k < len(f) else -1)
        print("   %-9s %s | %s | %s" % (c, " / ".join("%2d" % x for x in casos[c]["pouso"]), " ".join("%s%2d" % (x, cl.count(x)) for x in "ABCD"), txt))


if __name__ == "__main__": main()
