# -*- coding: utf-8 -*-
"""P04 SOLA: juiz só de humanos EM PÉ (medidas/sola_<tag>.csv do p04_sola.cs). Por pessoa: n quadros, mediana e 5º percentil da folga do calçado
(vértice mais baixo do pé − chão sob ele, raio do tornozelo para baixo). PASSA se |mediana| ≤ 8 mm e 5º percentil ≥ −8 mm (LEI do contato; o pé
que balança no passo puxa a mediana para cima, por isso a mediana e não o máximo). Com dois tags (antes depois) imprime antes × depois por pessoa.
Imprime "MEDIU n pessoas" antes do veredito; aborta com < 5 pessoas ou CSV ausente. Marca CHÃO SUSPEITO quando o chão não é piso (balcão, skate,
caixa) — é medida, não flutuação.
Uso: python -I julga_sola.py <tag> [<tag_depois>]"""
import sys, os, csv, statistics as st, collections
try: sys.stdout.reconfigure(encoding="utf-8")
except Exception: pass
AQUI = os.path.dirname(os.path.abspath(__file__))
SUSPEITO = ("balcao", "skate", "caixa", "mesa", "bmx", "cadeira", "banco")
def ler(tag):
    p = os.path.join(os.environ.get("P04_MEDIDAS", os.path.join(AQUI, "..", "medidas")), f"sola_{tag}.csv")
    if not os.path.exists(p): return None
    por = collections.defaultdict(list)
    for r in csv.DictReader(open(p, encoding="utf-8"), delimiter=";"): por[r["nome"]].append(r)
    return por
def resumo(rs):
    f = sorted(float(r["folga"]) for r in rs); med = st.median(f); p5 = f[max(0, int(0.05 * len(f)) - 0)] if f else float("nan")
    chao = collections.Counter(r["chao"] for r in rs).most_common(1)[0][0]; sc = rs[-1]["sola_calcado"]; pes = rs[-1]["tem_pes"]
    ok = abs(med) <= 0.008 and p5 >= -0.008
    return len(f), med, p5, chao, sc, pes, ok
def main():
    a = ler(sys.argv[1]); d = ler(sys.argv[2]) if len(sys.argv) > 2 else None
    if a is None: print(f"ABORTA: sola_{sys.argv[1]}.csv não existe"); sys.exit(2)
    alvo = d if d is not None else a
    if len(sys.argv) > 2 and d is None: print(f"ABORTA: sola_{sys.argv[2]}.csv não existe"); sys.exit(2)
    print(f"MEDIU {len(alvo)} pessoas" + (f" (antes {len(a)})" if d is not None else ""))
    if len(alvo) < 5: print("ABORTA: menos de 5 pessoas em pé medidas"); sys.exit(3)
    ruins = 0; suspeitos = 0
    for nome in sorted(set(a) | set(d or {})):
        ra = resumo(a[nome]) if nome in a else None; rd = resumo(d[nome]) if d and nome in d else None
        r = rd or ra; sus = any(s in r[3].lower() for s in SUSPEITO)
        if sus: suspeitos += 1
        elif d is None or rd: ruins += 0 if r[6] else 1
        txt = lambda x: f"mediana {x[1]*1000:+.0f} mm, p5 {x[2]*1000:+.0f} mm ({x[0]} q)" if x else "—"
        print(f"{nome[:38]:38s} | antes {txt(ra)}" + (f" | depois {txt(rd)}" if d is not None else "") +
              f" | chão {r[3][:30]} | sola calçado {float(r[4])*1000:.0f} mm | PesNoChao {'sim' if r[5]=='1' else 'NÃO'} | " +
              ("CHÃO SUSPEITO (medida)" if sus else ("PASSA" if r[6] else "FALHA")))
    print(f"VEREDITO: {ruins} pessoas fora da LEI (±8 mm) | {suspeitos} com chão suspeito (não contam)")
    sys.exit(0 if ruins == 0 else 1)
if __name__ == "__main__": main()
