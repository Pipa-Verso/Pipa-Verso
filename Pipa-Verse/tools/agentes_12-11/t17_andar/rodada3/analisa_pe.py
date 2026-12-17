# t17 rodada 3: lê rodada3/med3_<trecho>.txt (t17_prova3.cs) e mede o deslize do pé de verdade.
# Apoio = tornozelo (osso Foot) E ponta (osso Toes) a <= 3 cm das suas alturas mínimas no trecho (pé chato no chão), por >= 4 quadros.
# Em cada apoio: velocidade do MEIO DO PÉ (média tornozelo+ponta) no mundo, na direção do andar (mediana do apoio) = deslize
# (+ = escorrega para a frente, − = para trás); recuo do pé em relação ao corpo / ritmo = velocidade natural do clipe.
# Critério Lei do Eduardo (contato na malha <= 8 mm): |deslize| <= 0,10 m/s (= 8 mm em 80 ms).
import sys, io, os, math, statistics as st
D = os.path.dirname(os.path.abspath(__file__)) + "/"
TR = [("antes_andar", 2.0, 1.0), ("antes_correr", 5.2, 1.0), ("depois_andar", 2.6, 2.6 / 2.0), ("depois_correr", 6.2, 6.2 / 5.2)]

def ler(p):
    L = []
    for ln in io.open(p, encoding="utf-8"):
        a = ln.split()
        if len(a) < 25 or float(a[0]) < 1.2: continue
        f = lambda i: float(a[i])
        L.append(dict(t=f(0), x=f(2), y=f(3), z=f(4), te=(f(6), f(7), f(8)), td=(f(10), f(11), f(12)),
                      ae=(f(18), f(19), f(20)), ad=(f(22), f(23), f(24))))
    return L

def main():
    out = []
    for nome, v, ritmo in TR:
        p = D + "med3_" + nome + ".txt"
        if not os.path.exists(p): out.append(f"{nome}: sem arquivo"); continue
        R = ler(p)
        if len(R) < 30: out.append(f"{nome}: poucas amostras ({len(R)})"); continue
        dx, dz = R[-1]["x"] - R[0]["x"], R[-1]["z"] - R[0]["z"]; n = math.hypot(dx, dz); d = (dx / n, dz / n)
        vreal = n / (R[-1]["t"] - R[0]["t"])
        linha = [f"{nome}: corpo {vreal:.2f} m/s (pedido {v}), ritmo da animação {ritmo:.2f}x"]
        for lado, kt, ka in (("esq", "te", "ae"), ("dir", "td", "ad")):
            ht = [r[kt][1] - r["y"] for r in R]; ha = [r[ka][1] - r["y"] for r in R]
            mt, ma = min(ht), min(ha)
            apoio = [ht[i] <= mt + 0.03 and ha[i] <= ma + 0.03 for i in range(len(R))]
            desl, nat = [], []
            i = 0
            while i < len(R):
                if not apoio[i]: i += 1; continue
                j = i
                while j < len(R) and apoio[j]: j += 1
                if j - i >= 4:
                    vs, rs = [], []
                    for k in range(i + 1, j):
                        dt = R[k]["t"] - R[k - 1]["t"]
                        if dt <= 0: continue
                        m1 = [(R[k][kt][c] + R[k][ka][c]) / 2 for c in (0, 2)]; m0 = [(R[k - 1][kt][c] + R[k - 1][ka][c]) / 2 for c in (0, 2)]
                        vf = ((m1[0] - m0[0]) * d[0] + (m1[1] - m0[1]) * d[1]) / dt
                        vb = ((R[k]["x"] - R[k - 1]["x"]) * d[0] + (R[k]["z"] - R[k - 1]["z"]) * d[1]) / dt
                        vs.append(vf); rs.append(vb - vf)
                    if vs: desl.append(st.median(vs)); nat.append(st.median(rs) / ritmo)
                i = j
            if desl:
                linha.append(f"   pé {lado}: {len(desl)} apoios, deslize mediano {st.median(desl):+.2f} m/s (pior {max(desl, key=abs):+.2f}); "
                             f"velocidade natural do clipe ≈ {st.median(nat):.2f} m/s; {'OK' if abs(st.median(desl)) <= 0.10 else 'DESLIZA'}")
            else:
                linha.append(f"   pé {lado}: nenhum apoio detectado")
        out += linha
    txt = "\n".join(out)
    io.open(D + "deslize.txt", "w", encoding="utf-8").write(txt + "\n")
    print(txt)

if __name__ == "__main__":
    main()
