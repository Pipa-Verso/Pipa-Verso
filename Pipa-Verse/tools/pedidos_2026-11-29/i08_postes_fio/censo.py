# i08: censo de postes SEM FIO, lido dos arquivos (sem Unity).
#  Rede nova (RE): vãos/ramais planejados (rede_nova.json) que existem com MALHA no RE_Fiacao.glb / RE_Ramais.glb,
#  menos os apagados da cena pelo T12 (t12_plano_unity.txt) e T12b (t12b_plano_unity.txt).
#  Vila / Laje Nova: postes da cena (Vila_Rua/Poste*, PosteEnergia_LN*) x pontas das malhas dos cabos (pontas.pkl do T12b), menos T12b.
import json, struct, re, pickle, sys, collections, numpy as np
from base import *
T = "D:/Pipa Verse/Pipa-Verse/"
R = json.load(open(T + "tools/energia/cidade/rede_nova.json", encoding="utf-8")); P = R["postes"]
EIX = json.load(open(T + "tools/malha/malha.json", encoding="utf-8"))["_eixos"]
def glb_nos(f):
    b = open(f, "rb").read(); n = struct.unpack("<I", b[12:16])[0]; return json.loads(b[20:20 + n])["nodes"]
RE = T + "PipaVerse-Unity63/Assets/PipaVerse/Cenario/RedeEletrica/"
_NF = glb_nos(RE + "RE_Fiacao.glb")
com_malha = {x["name"] for x in _NF if "mesh" in x}
VAOS_GLB = [(int(m.group(1)), int(m.group(2))) for m in (re.match(r"^Fios_RE_(\d{4})_(\d{4})$", x.get("name", "")) for x in _NF) if m]
ram_malha = {x["name"] for x in glb_nos(RE + "RE_Ramais.glb") if "mesh" in x}
t12 = open(T + "tools/pedidos_2026-11-26/t02_t12_fios/t12_plano_unity.txt", encoding="utf-8").read()
t12b = open(T + "tools/pedidos_2026-11-26/t12b_fios_mapa/t12b_plano_unity.txt", encoding="utf-8").read()
fora_v = {f"Fios_RE_{a}_{b}" for a, b in re.findall(r"^V\|(\d{4})\|(\d{4})\|", t12, re.M)} | set(re.findall(r"^O\|(Fios_RE_\d{4}_\d{4})\|", t12b, re.M))
fora_v.add("Fios_RE_0581_0497")      # já tinha saído antes do T12 (PROVA do T02/T12)
fora_r = {f"Ramal_RE_{i}" for i in re.findall(r"^R\|(\d{4})\|", t12, re.M)}
CONSERTO = set(sys.argv[1:]) and json.load(open(sys.argv[1]))["vaos"] or []
def nome(a, b): return f"Fios_RE_{a:04d}_{b:04d}"
def regiao(i):
    p = P[i]; e = EIX[p["linha"]]["nome"] if p["linha"] is not None and p["linha"] < len(EIX) else "?"
    return e
import os
NOVOS_RE = [(v["a"], v["b"]) for v in json.load(open("i08b_novos.json", encoding="utf-8"))["novos"]] if os.path.exists("i08b_novos.json") else []
def censo(extra=(), novos=()):
    grau = collections.Counter()
    for a, b in novos: grau[a] += 1; grau[b] += 1
    for a, b in VAOS_GLB:
        n = nome(a, b)
        if n in fora_v: continue
        if n in com_malha or n in extra: grau[a] += 1; grau[b] += 1
    for i, r in enumerate(R["ramais"]):
        n = f"Ramal_RE_{i:04d}"
        if n in ram_malha and n not in fora_r: grau[r["de"]] += 1
    sem = [i for i in range(len(P)) if grau[i] == 0]
    return sem
if __name__ == "__main__":
    vazios = sorted(n for n in {nome(a, b) for a, b in VAOS_GLB} if n not in com_malha)
    print("vãos RE no RE_Fiacao.glb SEM malha (nó vazio):", len(vazios)); print("  apagados depois pelo T12:", sorted(set(vazios) & fora_v))
    alvo = [n for n in vazios if n not in fora_v]; print("  vazios que ficam na cena (alvo do conserto):", len(alvo))
    for tit, ex, nv in (("ANTES", (), ()), ("DEPOIS do I08 (46 vãos vazios ganham cabo)", set(alvo), ()), ("DEPOIS do I08 + I08b (vãos novos pela regra do T12)", set(alvo), NOVOS_RE)):
        sem = censo(ex, nv); c = collections.Counter(regiao(i) for i in sem)
        print(f"\n{tit}: postes RE sem nenhum fio (vão nem ramal): {len(sem)} de {len(P)}")
        for k, v in c.most_common(): print(f"   {k:28s} {v:3d}  ", [f"{i}({P[i]['x']:.0f};{P[i]['y']:.0f})" for i in sem if regiao(i) == k])
    json.dump({"vaos": alvo}, open("i08_alvo.json", "w"), indent=0)
    # Vila / Laje Nova (redes antigas)
    pt = pickle.load(open(T + "tools/pedidos_2026-11-26/t12b_fios_mapa/pontas.pkl", "rb"))
    fora_b = set(re.findall(r"^O\|(\S+?)\|", t12b, re.M))
    ends = np.array([e[:2] for k, v in pt.items() if k not in fora_b and k not in fora_v and not k.startswith(("Fios_RE", "Ramal_RE")) for e in (v["A"], v["B"])])
    from scipy.spatial import cKDTree
    kd = cKDTree(ends)
    for rot, rx in (("Vila (Vila_Rua/Poste*)", r"Bairro_Vila/Vila_Rua/Poste"), ("Laje Nova (PosteEnergia_LN*)", r"Bairro_LajeNova/PosteEnergia_LN")):
        ps = []
        for ti, (g, fa, M) in trs.items():
            c = caminho(ti)
            if re.search(rx + r"[^/]*$", c) and ativo(ti):
                W = mundo(ti); ps.append((gos[g][0], W[0, 3], W[2, 3]))
        sem = [p for p in ps if not kd.query_ball_point(p[1:], 2.5)]
        print(f"\n{rot}: {len(ps)} postes, sem ponta de cabo a 2,5 m: {len(sem)}", [(n, round(x), round(z)) for n, x, z in sem])
    if os.path.exists("i08b_ln.json"):
        L_ = json.load(open("i08b_ln.json", encoding="utf-8"))
        lig = {f"PosteEnergia_LN_{v[k]:03d}" for v in L_["novos"] for k in ("a", "b")}
        antes = L_["postes_sem_fio_antes"]; depois = [p for p in antes if p not in lig]
        print(f"\nLaje Nova (pelo NOME dos Fios_LN da cena + pontas de ramal): ANTES {len(antes)} {antes}")
        print(f"Laje Nova DEPOIS do I08b ({len(L_['novos'])} vãos novos): {len(depois)} {depois}")
