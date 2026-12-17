# 26/11/2026 (ANDAR_NPCS): o JOGADOR no mesmo medidor dos NPCs — velocidade, ritmo e deslize no platô, de um ou mais locais.
# Uso: python -I jbi_jogador.py <local> [<local> ...]     (lê medidas/jbn_<local>_agora_apoios.csv, linhas "JOGADOR")
# Sai com 0 e imprime uma linha por local; "sem platôs" quando não houver 5 ou mais.
import csv, os, sys
M = os.environ.get("JBN_M") or os.path.join(os.path.dirname(os.path.abspath(__file__)), "medidas")


def f(x):
    try: return float(x)
    except ValueError: return float("nan")


def med(v): v = sorted(v); return v[len(v) // 2] if v else float("nan")


for local in sys.argv[1:]:
    p = os.path.join(M, f"jbn_{local}_agora_apoios.csv")
    if not os.path.exists(p): print(f"JOGADOR em {local}: sem o csv de apoios"); continue
    L = [l for l in csv.DictReader(open(p, encoding="utf-8"), delimiter=";") if l["npc"] == "JOGADOR" and l["clipe_real"].startswith("andar") and f(l["amostras_plato"]) >= 3 and f(l["corpo_plato_mm"]) > 1]
    if len(L) < 5: print(f"JOGADOR em {local}: sem platôs suficientes ({len(L)})"); continue
    r = med([f(l["frente_plato_mm"]) / f(l["corpo_plato_mm"]) for l in L])
    print(f"JOGADOR em {local}: clipe {L[0]['clipe_real']}; corpo {med([f(l['vel_corpo']) for l in L]):.2f} m/s; ritmo {med([f(l['ritmo']) for l in L]):.3f}; "
          f"deslize no platô {med([f(l['deslize_plato_m_s']) for l in L]):.3f} m/s ({len(L)} platôs); pé÷corpo {100 * r:+.1f} %")
