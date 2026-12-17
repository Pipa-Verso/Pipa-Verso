# Censo (leitura do YAML, sem Unity) dos colisores SEM DESENHO de uma cena:
#  A = colisor ligado em objeto DESLIGADO (na build vira parede invisível pelo Separar antigo)
#  B = colisor ligado, objeto ligado, MeshRenderer do próprio objeto DESLIGADO
#  C = colisor ligado, objeto ligado, sem MeshRenderer ligado nele nem em nenhum filho (nem prefab filho)
# Uso: python censo.py indice.pkl saida.tsv
import sys, collections
sys.path.insert(0, "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-01/10_colisao_fantasma/scripts")
import base
base.carregar(sys.argv[1]); from base import *
filhos = collections.defaultdict(list); pifilho = set()
for k, t in TR.items():
    pai = t["pai"] if not t["stripped"] else (PI.get(t["pi"]) or {}).get("pai")
    if pai and pai != "0":
        filhos[pai].append(k)
        if t["stripped"]: pifilho.add(pai)
for pi in PI.values():
    if pi["pai"] and pi["pai"] != "0": pifilho.add(pi["pai"])
def tem_desenho(tid, prof=0):
    t = TR[tid]
    if t["stripped"]: return True
    g = GO.get(t["go"])
    if g and g["ativo"] == "0": return False
    if MR.get(t["go"]) == "1": return True
    if tid in pifilho: return True
    return any(tem_desenho(f, prof+1) for f in filhos.get(tid, []))
N = {"64":"MeshCollider","65":"Box","136":"Capsule","135":"Sphere"}
cont = collections.Counter(); out = []
for c in COL:
    if c["en"] != "1" or c["trig"] == "1": continue
    tid = GO2TR.get(c["go"])
    if not tid: continue
    if not ativo_hier(tid): cat = "A_OBJETO_DESLIGADO"
    elif MR.get(c["go"]) == "0": cat = "B_RENDER_DESLIGADO"
    elif not tem_desenho(tid): cat = "C_SEM_RENDER"
    else: continue
    cont[cat] += 1
    p = mundo(tid)[0]
    extra = nome_malha(c.get("mesh")) if c["cls"] == "64" else (str(c.get("size")) if c["cls"] == "65" else "")
    out.append((cat, caminho(tid), N.get(c["cls"], c["cls"]), "x %.1f y %.1f z %.1f" % tuple(p), GO[c["go"]].get("layer"), c["go"], c["fid"], extra))
print(dict(cont))
with open(sys.argv[2], "w", encoding="utf-8") as h:
    h.write("categoria\tcaminho\ttipo\tposicao\tlayer\tgo_fid\tcol_fid\tmalha_ou_tamanho\n")
    for r in sorted(out): h.write("\t".join(map(str, r)) + "\n")
