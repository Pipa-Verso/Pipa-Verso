# t03: lê os logs do t03_bike.cs (antes/depois) e mede arrancada, ré e freio; desenha as curvas de velocidade em fotos/curvas.png
import sys, io, os
import matplotlib; matplotlib.use("Agg"); import matplotlib.pyplot as plt
D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t03_re_bike/"

def ler(rot):
    p = D + "log_" + rot + ".txt"
    if not os.path.exists(p): return None
    L = []
    for ln in io.open(p, encoding="utf-8"):
        c = ln.rstrip("\n").replace(",", ".").split("\t")   # 13/11 (avaliador Fase E): o log sai com vírgula decimal (pt-BR); sem isto float() falhava e nada era medido
        if len(c) < 12 or c[0] == "t": continue
        try: L.append(dict(t=float(c[0]), k=c[2], v=float(c[3]), vm=float(c[4]), th=float(c[5]), pe=float(c[8]), pd=float(c[9])))
        except ValueError: pass
    return L

def medir(L, nome):
    out = []
    def primeiro(cond, ini=0.0):
        for r in L:
            if r["t"] >= ini and cond(r): return r["t"]
        return None
    tW = primeiro(lambda r: "W" in r["k"])
    if tW is not None:
        vmax = max(r["v"] for r in L if "W" in r["k"])
        for alvo in (4.5, 11.0):
            if vmax >= alvo - 0.05:
                t = primeiro(lambda r: r["v"] >= alvo - 0.05, tW); out.append(f"{nome}: arrancada 0→{alvo} m/s em {t - tW:.2f} s")
        out.append(f"{nome}: v máx com W = {vmax:.2f} m/s (medida {max(r['vm'] for r in L if 'W' in r['k']):.2f})")
    tS = primeiro(lambda r: "S" in r["k"].replace("LeftShift", ""))   # 13/11: o "S" de "WLeftShift" não é o freio
    if tS is not None:
        v0 = [r["v"] for r in L if r["t"] < tS][-1]
        tp = primeiro(lambda r: r["v"] <= 0.05, tS)
        if tp is not None:
            d = 0.0; prev = None
            for r in L:
                if tS <= r["t"] <= tp:
                    if prev: d += 0.5 * (r["v"] + prev["v"]) * (r["t"] - prev["t"])
                    prev = r
            out.append(f"{nome}: freio de {v0:.2f} m/s até parar em {tp - tS:.2f} s ({d:.2f} m)")
            vre = min(r["v"] for r in L if r["t"] >= tp)
            out.append(f"{nome}: ré máx {vre:.2f} m/s (medida {min(r['vm'] for r in L if r['t'] >= tp):.2f})")
            t3 = primeiro(lambda r: r["v"] <= vre + 0.05, tp)
            out.append(f"{nome}: ré 0→{-vre:.2f} m/s em {t3 - tp:.2f} s")
    pes = [r["pe"] for r in L if r["pe"] > 0] + [r["pd"] for r in L if r["pd"] > 0]
    if pes: out.append(f"{nome}: pé–pedal (osso do pé ao centro do pedal) {min(pes):.1f}–{max(pes):.1f} cm")
    return out

def main(pares):
    fig, axs = plt.subplots(1, len(pares), figsize=(6.5 * len(pares), 4.2), squeeze=False)
    linhas = []
    for ax, (titulo, a, b) in zip(axs[0], pares):
        for rot, cor, nome in ((a, "#c0392b", "antes"), (b, "#1e8449", "depois")):
            L = ler(rot)
            if not L: continue
            ax.plot([r["t"] for r in L], [r["v"] for r in L], color=cor, label=nome + " (v interna)")
            ax.plot([r["t"] for r in L], [r["vm"] for r in L], color=cor, alpha=0.35, lw=0.8, label=nome + " (medida)")
            linhas += medir(L, f"{titulo} {nome}")
        ax.axhline(0, color="#888", lw=0.6); ax.set_title(titulo); ax.set_xlabel("s"); ax.set_ylabel("m/s"); ax.legend(fontsize=7); ax.grid(alpha=0.3)
    fig.tight_layout(); fig.savefig(D + "fotos/curvas.png", dpi=110)
    io.open(D + "medidas.txt", "w", encoding="utf-8").write("\n".join(linhas) + "\n")
    print("\n".join(linhas))

if __name__ == "__main__":
    # uso: python curvas.py "Titulo:rotAntes:rotDepois" ...
    main([tuple(x.split(":")) for x in sys.argv[1:]])
