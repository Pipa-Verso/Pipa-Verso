# 26/11/2026 (ANDAR_NPCS): sola×chão de quem ANDA, chave desligada × ligada, pelos csv do medidor corrigido (folgaE_mm/folgaD_mm por quadro).
# Uso: python -I jbg_sola.py <local desligada> <local ligada> [<nome exato, ex. JOGADOR>]     (lê medidas/jbn_<local>_agora.csv)
# Imprime o pé mais baixo (percentil 2 da menor folga dos dois pés, por quadro; alvo −1…+8 mm no apoio) e sai com 1 se a ligada PIOROU:
# mais de 2 mm mais fundo que a desligada E abaixo de −1 mm. Sai com 2 se não houver dados dos dois lados.
import csv, os, sys
SO = sys.argv[3] if len(sys.argv) > 3 else ""
M = os.environ.get("JBN_M") or os.path.join(os.path.dirname(os.path.abspath(__file__)), "medidas")


def baixo(local):
    p = os.path.join(M, f"jbn_{local}_agora.csv"); v = []
    if not os.path.exists(p): return None, 0
    with open(p, encoding="utf-8") as f:
        r = csv.reader(f, delimiter=";"); h = next(r); i = {c: k for k, c in enumerate(h)}
        for l in r:
            if not l[i["fase"]].startswith("npc:") or not l[i["anim"]].startswith("andar"): continue
            if SO and l[i["fase"]][4:] != SO: continue
            try: a, b = float(l[i["folgaE_mm"]]), float(l[i["folgaD_mm"]])
            except ValueError: continue
            if a == a and b == b: v.append(min(a, b))
    if len(v) < 30: return None, len(v)
    v.sort(); return v[int(0.02 * len(v))], len(v)


d, nd = baixo(sys.argv[1]); l, nl = baixo(sys.argv[2])
if d is None or l is None: print(f"sola: sem dados suficientes (desligada {nd} quadros, ligada {nl})"); sys.exit(2)
pior = l < d - 2.0 and l < -1.0
print(f"sola×chão de {SO or 'quem anda'} (percentil 2 do pé mais baixo): desligada {d:+.1f} mm ({nd} quadros) -> ligada {l:+.1f} mm ({nl} quadros)" + ("  <- PIOROU" if pior else ""))
sys.exit(1 if pior else 0)
