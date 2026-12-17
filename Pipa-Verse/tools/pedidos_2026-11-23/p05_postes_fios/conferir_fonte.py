# P05_FONTE (24/11): conferência PELO DISCO depois de gravar a fonte — fonte ReeloCity.unity × cenas de setor remendadas.
# Postes (126 do passo I + 7 do passo H): mesma posição (diferença em cm); cabos (158): a fonte usa a MESMA malha _P05I do setor.
import json, pickle, re, subprocess, numpy as np, collections, sys
from cena_setores import ler
from overrides import extrair
U = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/"
FONTE = U + "Cenas/ReeloCity.unity"
subprocess.run([sys.executable, "cena_setores.py"], check=True, capture_output=True)   # setores de agora (com as luzes do lado da praça)
t = pickle.load(open("setores_rede.pkl", "rb"))
fonte = ler(FONTE); tx = open(FONTE, encoding="utf-8").read(); ov = extrair(tx)
def guid_de(caminho):
    for l in open(caminho.replace("\\", "/") + ".meta", encoding="utf-8"):
        if l.startswith("guid:"): return l.split()[1]
mapa = {}
for l in open("malhas_P05I.txt", encoding="utf-8"):
    nome, a, cam = l.strip().split("|"); mapa[(nome, a)] = guid_de("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/" + cam if not cam.startswith("D:") else cam)
P4 = json.load(open("plano4.json")); H = json.load(open("luz7.json"))
alvo_poste = {r["poste"]: np.array(r["para"]) for r in H}
for m in P4["movimentos"]: alvo_poste[m["poste"]] = np.array(m["de"]) + np.array(m["d"])
# ---- postes: setor (Perto) × fonte
def raiz(lista, nome, perto_de):
    c = [o for o in lista if o["nome"] == nome and o["raiz_poste"] == nome]
    return min(c, key=lambda o: np.linalg.norm(o["W"][:3, 3] - perto_de)) if c else None
# RE: overrides de posição do prefab (mundo = (-x, y, -z) do local). O Unity só grava o componente que mudou: o que falta é o
# padrão do próprio poste no RE_Postes.glb (mundo = (gx, gy, -gz)); sem override nenhum, o poste está no padrão.
from glb import Glb
glbp = {n["name"]: n for n in Glb("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/RedeEletrica/RE_Postes.glb").J["nodes"]}
ovs = list(ov["Postes"]["pos"].values())
def pos_fonte_re(nome, ps):
    g = glbp[nome].get("translation", [0, 0, 0]); D = np.array([-g[0], g[1], g[2]])   # local padrão
    cands = [D] + [np.array([o.get("x", D[0]), o.get("y", D[1]), o.get("z", D[2])]) for o in ovs]
    W = np.array([[-c[0], c[1], -c[2]] for c in cands]); return float(np.linalg.norm(W - ps, axis=1).min())
dif_p, falta_p = [], []
for nome, alvo in alvo_poste.items():
    s = raiz([o for o in t if o["cena"].startswith(("Perto", "ReeloCity"))], nome, alvo)
    if s is None: falta_p.append((nome, "setor")); continue
    ps = s["W"][:3, 3]
    if nome.startswith("Poste_RE_"):
        d = pos_fonte_re(nome, ps)
    else:
        f = raiz(fonte, nome, ps)
        if f is None: falta_p.append((nome, "fonte")); continue
        d = float(np.linalg.norm(f["W"][:3, 3] - ps));
        if nome in [r["poste"] for r in H] and not f["ativo"]: falta_p.append((nome, "desligado na fonte"))
    dif_p.append((nome, round(d * 100, 2)))
# ---- cabos: malha da fonte = malha do setor (_P05I)
guids_fonte = {o["nome"]: o["malha"][1] for o in fonte if o["raiz_fio"] and o["malha"]}
guids_ov = set(re.findall(r"guid: (\w+)", " ".join(list(ov["Fiacao"]["mesh"].values()) + list(ov["Ramais"]["mesh"].values()))))
def num(a): return np.array([float(x.replace(",", ".")) for x in re.findall(r"-?\d+,\d+", a)])
ok_c, ruim_c = 0, []
for d in P4["deformacoes"]:
    # a chave do C# é F2 com vírgula (pt-BR) e arredonda 9,405 para 9,41 (o Python dá 9,40): casa por número, tolerância 1 cm
    g = next((gg for (n, a), gg in mapa.items() if n == d["cabo"] and np.abs(num(a) - np.array(d["a"])).max() <= 0.011), None)
    if g is None: ruim_c.append((d["cabo"], "sem malha no remendo")); continue
    if guids_fonte.get(d["cabo"]) == g or g in guids_ov: ok_c += 1
    else: ruim_c.append((d["cabo"], "fonte usa outra malha"))
difs = np.array([x[1] for x in dif_p])
out = dict(postes=len(alvo_poste), postes_conferidos=len(dif_p), dif_cm_max=float(difs.max()) if len(difs) else None, postes_acima_1cm=[x for x in dif_p if x[1] > 1],
           faltando=falta_p, cabos=len(P4["deformacoes"]), cabos_mesma_malha=ok_c, cabos_diferentes=ruim_c)
json.dump(out, open("conferir_fonte.json", "w"), indent=1)
print(f"postes: {len(dif_p)} de {len(alvo_poste)} conferidos | diferença máx {out['dif_cm_max']} cm | acima de 1 cm: {len(out['postes_acima_1cm'])} | faltando: {falta_p[:5]}")
print(f"cabos: {ok_c} de {len(P4['deformacoes'])} com a mesma malha do setor | diferentes: {ruim_c[:5]}")
