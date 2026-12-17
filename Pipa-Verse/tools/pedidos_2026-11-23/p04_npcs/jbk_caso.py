# 26/11/2026 (ANDAR_NPCS): um CASO de um local, pelos platôs do medidor, com a AUTO-PROVA de repetição.
# Uso: python -I jbk_caso.py <local> <JOGADOR|jog_correr|npc_andar|npc_correr> [--repete] [--inteiro] [--por-npc]
#   --inteiro (CORRIDA): no lugar do platô usa o apoio inteiro — velocidade horizontal do MESMO vértice da sola enquanto ele está a ≤ 15 mm do
#     chão (coluna deslize_m_s), com 3 quadros ou mais; vale igual para o jogador correndo (jog_correr) e para o NPC.
#   --por-npc: uma linha por NPC com 10 platôs ou mais, cada uma com as duas metades (REPETE / NÃO REPETE); a saída é a do pior.
#   JOGADOR = linhas do jogador (clipe andar*); npc_andar = NPCs com clipe real andar*; npc_correr = NPCs com clipe real correr.
#   Só entram platôs com a pose nova em 95 % ou mais dos quadros do apoio (correr: 2 amostras ou mais; andar: 3 ou mais — é o medidor que decide).
# Imprime: platôs, deslize mediano (m/s), pé÷corpo, velocidade do corpo, ritmo, duração e amostras do platô, pose nova %, na tela %.
# Com --repete: divide os platôs em duas metades NA ORDEM EM QUE FORAM MEDIDOS e compara as medianas — a mesma janela medida duas vezes seguidas.
#   Diferença ≤ 0,03 m/s = "REPETE"; senão "MEDIDOR NÃO REPETE" (saída 4). Menos de 10 platôs = "POUCOS PLATÔS" (saída 3).
# Saída 0 = ok e ≤ 0,10 m/s; 1 = ok e acima de 0,10; 3 = poucos platôs; 4 = não repete; 2 = sem o csv.
import csv, os, sys
M = os.environ.get("JBN_M") or os.path.join(os.path.dirname(os.path.abspath(__file__)), "medidas")


def f(x):
    try: return float(x)
    except ValueError: return float("nan")


def med(v): v = sorted(x for x in v if x == x); return v[len(v) // 2] if v else float("nan")


local, caso = sys.argv[1], sys.argv[2]; INTEIRO = "--inteiro" in sys.argv
p = os.path.join(M, f"jbn_{local}_agora_apoios.csv")
if not os.path.exists(p): print(f"{caso} em {local}: sem o csv de apoios"); sys.exit(2)
L = []
for l in csv.DictReader(open(p, encoding="utf-8"), delimiter=";"):
    jog = l["npc"] == "JOGADOR"; cl = l["clipe_real"]
    if caso == "JOGADOR" and not (jog and cl.startswith("andar")): continue
    if caso == "jog_correr" and not (jog and cl == "correr"): continue
    if caso == "npc_andar" and (jog or not cl.startswith("andar")): continue
    if caso == "npc_correr" and (jog or cl != "correr"): continue
    if f(l.get("tempo_novo_pct", "100")) < 95: continue
    if INTEIRO:
        if f(l["quadros"]) < 3 or not f(l["duracao_s"]) > 0: continue
        l["deslize_plato_m_s"] = l["deslize_m_s"]; l["plato_s"] = l["duracao_s"]; l["amostras_plato"] = l["quadros"]; l["frente_plato_mm"] = "nan"; l["corpo_plato_mm"] = "1"
    elif f(l["amostras_plato"]) < 2 or not f(l["corpo_plato_mm"]) > 1: continue
    L.append(l)
if "--por-npc" in sys.argv:
    por = {}; pior = 0
    for l in L: por.setdefault(l["npc"], []).append(l)
    for nome, v in sorted(por.items(), key=lambda x: -len(x[1])):
        if len(v) < 10: continue
        dd = med([f(x["deslize_plato_m_s"]) for x in v]); rr = med([f(x["frente_plato_mm"]) / f(x["corpo_plato_mm"]) for x in v]); h = len(v) // 2
        a = med([f(x["deslize_plato_m_s"]) for x in v[:h]]); b = med([f(x["deslize_plato_m_s"]) for x in v[h:]]); rep = abs(a - b) <= 0.03
        pior = max(pior, 4 if not rep else (1 if dd > 0.10 else 0))
        print(f"{nome} em {local}: {len(v)} platôs; deslize {dd:.3f} m/s; pé÷corpo {100 * rr:+.1f} %; corpo {med([f(x['vel_corpo']) for x in v]):.2f} m/s; ritmo {med([f(x['ritmo']) for x in v]):.3f}; metades {a:.3f} × {b:.3f}: " + ("REPETE" if rep else "NÃO REPETE") + ("" if dd <= 0.10 else "  <- ACIMA DE 0,10"))
    if not any(len(v) >= 10 for v in por.values()): print(f"{caso} em {local}: nenhum NPC com 10 platôs ou mais"); sys.exit(3)
    sys.exit(pior)
n = len(L)
if n == 0: print(f"{caso} em {local}: 0 platôs"); sys.exit(3)
d = med([f(l["deslize_plato_m_s"]) for l in L]); r = med([f(l["frente_plato_mm"]) / f(l["corpo_plato_mm"]) for l in L])
txt = (f"{caso} em {local}: {n} platôs; deslize {d:.3f} m/s; pé÷corpo {100 * r:+.1f} %; corpo {med([f(l['vel_corpo']) for l in L]):.2f} m/s; ritmo {med([f(l['ritmo']) for l in L]):.3f}; "
       f"platô {med([f(l['plato_s']) for l in L]):.3f} s com {med([f(l['amostras_plato']) for l in L]):.0f} amostras; pose nova {med([f(l.get('tempo_novo_pct', 'nan')) for l in L]):.0f} %; na tela {med([f(l.get('tela_pct', 'nan')) for l in L]):.0f} %")
if n < 10: print(txt + " — POUCOS PLATÔS (menos de 10)"); sys.exit(3)
if "--repete" in sys.argv:
    a = med([f(l["deslize_plato_m_s"]) for l in L[: n // 2]]); b = med([f(l["deslize_plato_m_s"]) for l in L[n // 2:]])
    if abs(a - b) > 0.03: print(txt + f" — 1ª metade {a:.3f} × 2ª metade {b:.3f} m/s: MEDIDOR NÃO REPETE"); sys.exit(4)
    txt += f" — 1ª metade {a:.3f} × 2ª metade {b:.3f} m/s: REPETE"
print(txt + ("" if d <= 0.10 else "  <- ACIMA DE 0,10")); sys.exit(0 if d <= 0.10 else 1)
