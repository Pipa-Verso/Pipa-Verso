# Passo 2: lista LEVE dos objetos do escopo (mesmo filtro do T03: predios/casas, so LOD0/sem LODGroup) com a matriz de mundo,
# + os parceiros de par (res_mundo.json) fora do escopo, + todos os usuarios das malhas .asset envolvidas (para malha compartilhada).
# Le a cena UMA vez (cena_cache.pkl do T03) e grava so o filtrado em objetos.json.
import os, sys, re, json
from collections import Counter
AQUI = os.path.dirname(os.path.abspath(__file__)); T03 = os.path.join(AQUI, "..", "t03_faces_predios"); sys.path.insert(0, T03); os.chdir(T03)
import mundo, lods
ESCOPO = re.compile(r"/Bairro_Vila/Vila_Casas/|/Bairro_LajeNova/(Predio_|Ponte|Passarela|Escada|Patamar|Laje_Principal)|/Vila_Mapa_EscadasLaje/|/CasasNovas/")
FORA_ESC = re.compile(r"Guarda_corpos")
DENTRO = re.compile(r"(?i)casa|predio|pr[eé]dio|laje|telhad|cobert|fachada|shop|loja|hall|galpao|barbearia|escada|mureta|frentepedra|frentespedra|/capa|corpo|torre|lp_|oficina|mecanica|loterica|quiosque|vestiario|pavilhao|apoio")
FORA = re.compile(r"(?i)/(chao|rua|calcad|terreno|agua|lago|fita|grama|asfalto|faixa|arvore|palmeira|pedra_fundo|seixo|elodea|floresta)|colis")
itens, _ = mundo.montar(); lodmap, _ = lods.ler()
r = json.load(open("res_mundo.json", encoding="utf-8")); info = r["info"]
parceiro = set()
for p in r["pares"]:
    a, b = info[p["a"]], info[p["b"]]
    ea = ESCOPO.search(a["caminho"]) and not FORA_ESC.search(a["caminho"]); eb = ESCOPO.search(b["caminho"]) and not FORA_ESC.search(b["caminho"])
    if ea or eb: parceiro.update([a["go"], b["go"]])
usos = Counter((i["arquivo"], i["mesh_fid"]) for i in itens)
out = []
for it in itens:
    lv = lodmap.get(it["mr"])
    if lv and min(k for _, k in lv) > 0: continue
    if FORA.search(it["caminho"]) or not DENTRO.search(it["caminho"]): continue
    esc = bool(ESCOPO.search(it["caminho"]) and not FORA_ESC.search(it["caminho"]))
    if not esc and it["go"] not in parceiro: continue
    if os.path.splitext(it["arquivo"])[1] not in (".asset", ".glb"): continue
    out.append(dict(go=it["go"], caminho=it["caminho"], arquivo=it["arquivo"], fid=it["mesh_fid"], escopo=esc,
                    usos=usos[(it["arquivo"], it["mesh_fid"])], M=it["M"].tolist()))
# todos os usuarios (inclusive LOD1/fora do filtro) das malhas .asset compartilhadas do escopo
comp = {(o["arquivo"], o["fid"]) for o in out if o["usos"] > 1 and o["arquivo"].endswith(".asset")}
todos = [dict(go=i["go"], caminho=i["caminho"], arquivo=i["arquivo"], fid=i["mesh_fid"], lod=lodmap.get(i["mr"]), M=i["M"].tolist())
         for i in itens if (i["arquivo"], i["mesh_fid"]) in comp]
json.dump(dict(objetos=out, usuarios_compartilhadas=todos), open(os.path.join(AQUI, "objetos.json"), "w", encoding="utf-8"), ensure_ascii=False)
print("objetos:", len(out), "no escopo:", sum(o["escopo"] for o in out), "parceiros fora:", sum(not o["escopo"] for o in out))
print("malhas .asset compartilhadas:", len(comp), "usuarios:", len(todos))
print(Counter(os.path.splitext(o["arquivo"])[1] for o in out))
