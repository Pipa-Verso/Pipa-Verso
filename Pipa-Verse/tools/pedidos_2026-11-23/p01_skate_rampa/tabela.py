# P01: tabela antes × depois a partir dos RESUMO das rodadas (medidas/rodada_*.txt).
import re, sys
D = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\medidas"
def ler(arq, pref):
    r = {}
    for l0 in open(D + "\\" + arq, encoding="utf-8", errors="replace"):
        if not l0.startswith("RESUMO " + pref + "_"): continue
        nome = l0.split(":")[0][len("RESUMO " + pref + "_"):]
        try: l = [x for x in open(D + "\\" + pref + "_" + nome + "_log.txt", encoding="utf-8", errors="replace") if x.startswith("RESUMO")][0]
        except Exception: l = l0   # a linha da rodada vem cortada em 900 caracteres; o log do teste tem a inteira
        g = lambda p: (re.search(p, l).group(1) if re.search(p, l) else "")
        r[nome] = dict(borda=g(r"v na borda ([-\d,NaN]+)"), vmin=g(r"v mín\. sobre ([-\d,]+)"), vmax=g(r"máx ([-\d,]+) \| altura"),
                       h=g(r"altura máx ([-\d,]+) m"), hmin=g(r"mín ([-\d,]+) m \|"), s=g(r"foi até s=([-\d,]+/[\d,]+)"),
                       res=g(r"\| (CRUZOU|VOLTOU|TRAVOU|CAIU|\?) v saída"), vs=g(r"v saída ([-\d,NaN]+)"),
                       reb=g(r"rebotes=(\d+)"), deg=g(r"degraus=(\d+)"), pulo=g(r"pulos automáticos sobre o obstáculo: (\d+)"),
                       junta=g(r"fora do limite (\d+)"), inv=g(r"máx ([\d.]+)° \(≤30\)"), membro=g(r"MEMBRO×CORPO: (\d+) q"),
                       membromm=g(r"pior ([\d.]+) mm"), pe=g(r"PÉ×OBJETO \(pé×shape\) máx dentro ([\d.]+) mm"))
    return r
a = ler(sys.argv[1], sys.argv[2]); b = ler(sys.argv[3], sys.argv[4])
print("| teste | ANTES: v borda → mín (m/s), altura máx, resultado | DEPOIS: v borda → mín (m/s), altura máx, resultado, v saída | LEI depois: juntas fora / inv-ev máx / membro×corpo / pé×shape |")
print("|---|---|---|---|")
for k in b:
    x = a.get(k); y = b[k]
    fa = f"{x['borda']} → {x['vmin']}, {x['h']} m, **{x['res']}**" + (f" (rebote {x['reb']})" if x['reb'] not in ("", "0") else "") + (f" (topo lido como degrau {x['deg']}×)" if x['deg'] not in ("", "0") else "") if x else "—"
    fb = f"{y['borda']} → {y['vmin']}, {y['h']} m, **{y['res']}** {y['vs']}" + (f" (rebote {y['reb']})" if y['reb'] not in ("", "0") else "")
    lei = f"{y['junta']} / {y['inv']}° / {y['membro']} q ({y['membromm']} mm) / " + (y['pe'] + " mm" if y['pe'] else "—")
    print(f"| {k} | {fa} | {fb} | {lei} |")
