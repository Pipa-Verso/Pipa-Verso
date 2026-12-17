# 26/11/2026 (P04 SOLA DO APOIO v6e): decisao POR PARTE depois do Play 13 (editor FECHADO, trava na mao, antes de soltar).
# Uso: python -I decidir_v6e.py <tag> [--so-dizer]     Sai com 0 = pelo menos uma parte fica (os padroes das chaves sao gravados em
# Avatar/PesNoChaoNpc.cs); 1 = nenhuma fica (a fila desfaz o aplicador inteiro).
# Cada parte (A faixa para todos, B uma conta por quadro, C descida no passo final, D contorno deitado, E pe por cima do degrau) e medida
# com so ela ligada contra a janela "base" (tudo desligado) do MESMO Play (a E contra a janela "Ebase", na mesma subida de escada). Fica se:
#  1) nenhum NPC que estava dentro da regua na base sai dela;
#  2) nenhum pe fica mais de 1 mm dentro do chao/objeto em situacao que na base nao ficava. So conta quando a mesma situacao (clipe, chao e
#     clipe do PES do quadro) apareceu na base para aquele NPC; senao e "sem comparacao" (listado, nao reprova);
#  3) custo pelo cronometro proprio (custo_proprio_<tag>.txt): B tem de BAIXAR; C, D, E nao podem subir mais de 0,05 ms; A pode subir ate
#     0,25 ms (decisao do coordenador das 05:50: a faixa para todos vale 0,21 ms);
#  4) Biomecanica (biomecanica_<tag>_todas.txt, tudo ligado): junta de PERNA fora (quadril, joelho, tornozelo) reprova C e E, as partes que
#     mexem em perna/quadril. Junta de braco/tronco e so listada: o ajuste dos pes nao gira braco (o ombro direito da Moradora alegre ja
#     saia do limite em 26/11 01:37, antes de existir v6d: medidas/biomecanica_solav4.txt).
import sys, os, re, csv, shutil, datetime

AQUI = os.path.dirname(os.path.abspath(__file__)); M = os.path.join(AQUI, "..", "medidas"); TAG = sys.argv[1]; SO_DIZER = "--so-dizer" in sys.argv
ALVO = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Avatar/PesNoChaoNpc.cs"
NOMES = {"A": "faixa da sola para todos", "B": "uma conta por quadro", "C": "descida no passo final", "D": "contorno do pe deitado", "E": "pe por cima do degrau", "G": "perna sobe na borda do degrau"}


def resumo(j):
    p = os.path.join(M, f"sola_apoio_{TAG}_{j}.csv")
    return {r["nome"]: r for r in csv.DictReader(open(p, encoding="utf-8"), delimiter=";")} if os.path.exists(p) else None


def quadros(j):
    p = os.path.join(M, f"sola_apoio_{TAG}_{j}_quadros.csv")
    return list(csv.DictReader(open(p, encoding="utf-8"), delimiter=";")) if os.path.exists(p) else None


def sit(r):
    return (r["nome"], r["clipe"], r["chao"], r.get("clipe_pes", "-").split("/")[0])


custo = {}
pc = os.path.join(M, f"custo_proprio_{TAG}.txt")
if os.path.exists(pc):
    for l in open(pc, encoding="utf-8"):
        m = re.match(r"PARTE=(\w+); ms=([0-9.]+); contas=([0-9.]+); chamadas=([0-9.]+); npcs=(\d+)", l)
        if m:
            custo[m.group(1)] = (float(m.group(2)), float(m.group(3)), float(m.group(4)), int(m.group(5)))
pernas_fora, outras_fora = [], []
pb = os.path.join(M, f"biomecanica_{TAG}_todas.txt")
bio_ok = os.path.exists(pb)
if bio_ok:
    for l in open(pb, encoding="utf-8", errors="replace"):
        if "FORA" in l:
            (pernas_fora if re.search(r"quadril|joelho|tornozelo", l, re.I) else outras_fora).append(l.strip()[:120])
print(f"DECISAO v6e ({TAG}) | custo (ms por quadro; contas da sola por quadro; npcs): " + "; ".join(f"{k}={v[0]:.3f}/{v[1]:.0f}/{v[3]}" for k, v in custo.items())
      + f" | Biomecanica com tudo ligado: pernas fora {len(pernas_fora)}, outras {len(outras_fora)} {outras_fora[:2]}")
fica = {}
for parte in "ABCDEG":
    base_j = "Ebase" if parte == "E" else "base"
    rb, rp, qb, qp = resumo(base_j), resumo(parte), quadros(base_j), quadros(parte)
    motivos, notas = [], []
    if rb is None or rp is None or qb is None or qp is None:
        motivos.append("falta a janela dela ou a base")
    else:
        saiu = [f"{n} ({rb[n]['apoio_min_mm']}..{rb[n]['apoio_max_mm']} -> {rp[n]['apoio_min_mm']}..{rp[n]['apoio_max_mm']})" for n in rb if n in rp and rb[n]["veredito"] == "dentro" and rp[n]["veredito"] == "FORA"]
        entrou = [n for n in rb if n in rp and rb[n]["veredito"] == "FORA" and rp[n]["veredito"] == "dentro"]
        if saiu:
            motivos.append("saiu da regua: " + "; ".join(saiu))
        if entrou:
            notas.append("entrou na regua: " + ", ".join(entrou))
        vistas = {}                      # situacao -> pior folga na base
        for r in qb:
            k = sit(r); f = float(r["folga"]) * 1000
            vistas[k] = min(vistas.get(k, 1e9), f)
        novo, semcomp = {}, {}
        for r in qp:
            f = float(r["folga"]) * 1000
            if f >= -1.0:
                continue
            k = sit(r)
            if k not in vistas:
                semcomp[k] = min(semcomp.get(k, 0.0), f)
            elif vistas[k] >= -1.0 or f < vistas[k] - 5.0:      # na base nao entrava, ou entrava 5 mm menos
                novo[k] = min(novo.get(k, 0.0), f)
        if novo:
            motivos.append("pe dentro que na base nao estava: " + "; ".join(f"{k[0]} {v:.1f} mm ({k[1]}, {k[2][:20]}, PES {k[3]}; base {vistas[k]:.1f})" for k, v in list(novo.items())[:4]))
        if semcomp:
            notas.append("pe dentro SEM comparacao na base: " + "; ".join(f"{k[0]} {v:.1f} mm ({k[1]}, {k[2][:20]}, PES {k[3]})" for k, v in list(semcomp.items())[:4]))
    if "base" in custo and parte in custo:
        dif = custo[parte][0] - custo["base"][0]
        notas.append(f"custo {custo['base'][0]:.3f} -> {custo[parte][0]:.3f} ms ({dif:+.3f}); contas {custo['base'][1]:.0f} -> {custo[parte][1]:.0f}")
        if parte == "B" and dif >= 0:
            motivos.append(f"nao baixou o custo ({dif:+.3f} ms)")
        if parte == "A" and dif > 0.25:
            motivos.append(f"custo subiu {dif:+.3f} ms (teto 0,25)")
        if parte in "CDEG" and dif > 0.05:
            motivos.append(f"custo subiu {dif:+.3f} ms (teto 0,05)")
    else:
        motivos.append("falta o custo dela ou da base")
    if parte in "CEG" and (pernas_fora or not bio_ok):
        motivos.append("Biomecanica: " + ("sem medida" if not bio_ok else "perna fora com tudo ligado: " + "; ".join(pernas_fora[:2])))
    fica[parte] = not motivos
    print(f"  [{parte}] {NOMES[parte]}: {'FICA' if fica[parte] else 'NAO FICA'}" + (" - " + " || ".join(motivos) if motivos else "") + (" | " + " | ".join(notas) if notas else ""))
# [F] limite de aducao do ombro (LimitePernasNpc.LimiteBracosNpc): fica se, com tudo ligado, nao ha junta de braco fora e ninguem saiu da regua
ombro_base = []
pbb = os.path.join(M, f"biomecanica_{TAG}_base.txt")
if os.path.exists(pbb):
    ombro_base = [l.strip()[:100] for l in open(pbb, encoding="utf-8", errors="replace") if "FORA" in l and not re.search(r"quadril|joelho|tornozelo", l, re.I)]
rb, rt = resumo("base"), resumo("todas")
saiu_t = [n for n in (rb or {}) if rt and n in rt and rb[n]["veredito"] == "dentro" and rt[n]["veredito"] == "FORA"]
mot_f = []
if not bio_ok:
    mot_f.append("sem Biomecanica com tudo ligado")
elif outras_fora:
    mot_f.append("junta de braco/tronco fora com ela ligada: " + "; ".join(outras_fora[:2]))
if saiu_t:
    mot_f.append("com tudo ligado saiu da regua: " + ", ".join(saiu_t))
fica["F"] = not mot_f
print(f"  [F] limite de aducao do ombro: {'FICA' if fica['F'] else 'NAO FICA'}" + (" - " + " || ".join(mot_f) if mot_f else "") + f" | bracos fora na base (ela desligada): {len(ombro_base)} {ombro_base[:1]}; com tudo ligado: {len(outras_fora)}")
if not any(fica.values()):
    print("  NENHUMA parte fica: desfazer o aplicador inteiro.")
    sys.exit(1)
if SO_DIZER:
    print("  --so-dizer: nada gravado.")
    sys.exit(0)
s = open(ALVO, encoding="utf-8", newline="").read()
trocas = [("public static bool LevantarNoDegrau = false;", f"public static bool LevantarNoDegrau = {'true' if fica['E'] else 'false'};"),
          ("public static bool UmaContaPorQuadro = false, ContornoDoPe = false, DescerNoFinal = false;",
           f"public static bool UmaContaPorQuadro = {'true' if fica['B'] else 'false'}, ContornoDoPe = {'true' if fica['D'] else 'false'}, DescerNoFinal = {'true' if fica['C'] else 'false'};"),
          ("public static float SOLA_PERTO_M = 20f, SOLA_FAIXA = 0.02f;", f"public static float SOLA_PERTO_M = {'60f' if fica['A'] else '20f'}, SOLA_FAIXA = 0.02f;"),
          ("public static bool PernaSobeNaBorda = false;", f"public static bool PernaSobeNaBorda = {'true' if fica['G'] else 'false'};")]
ALVO_F = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Avatar/LimitePernasNpc.cs"
sf = open(ALVO_F, encoding="utf-8", newline="").read()
if sf.count("public static bool LimiteBracosNpc = false;") != 1:
    print("  NAO GRAVEI os padroes: LimitePernasNpc.cs sem a chave LimiteBracosNpc = false")
    sys.exit(1)
for a, b in trocas:
    if s.count(a) != 1:
        print(f"  NAO GRAVEI os padroes: trecho aparece {s.count(a)}x: {a[:60]}")
        sys.exit(1)
shutil.copy2(ALVO, os.path.join(AQUI, "..", "antes", f"PesNoChaoNpc_{datetime.datetime.now():%Y-%m-%d_%H%M%S}_antes_dos_padroes_v6e.cs"))
for a, b in trocas:
    s = s.replace(a, b)
open(ALVO, "w", encoding="utf-8", newline="").write(s)
if fica["F"]:
    shutil.copy2(ALVO_F, os.path.join(AQUI, "..", "antes", f"LimitePernasNpc_{datetime.datetime.now():%Y-%m-%d_%H%M%S}_antes_dos_padroes_v6e.cs"))
    open(ALVO_F, "w", encoding="utf-8", newline="").write(sf.replace("public static bool LimiteBracosNpc = false;", "public static bool LimiteBracosNpc = true;"))
print("  GRAVADO em PesNoChaoNpc.cs: " + ", ".join(f"{p}={'ligada' if fica[p] else 'desligada'}" for p in "ABCDEFG") + ". Falta compilar e conferir no proximo Play com esses padroes.")
