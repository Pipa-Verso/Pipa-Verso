# -*- coding: utf-8 -*-
# I08c: censo final de postes de ENERGIA sem fio (RE + Laje Nova) depois de i08 + i08b + i08c, lido dos planos (sem Unity).
# Grafo de cada poste: vãos com malha que ficam na cena (glb - T12/T12b + 46 do i08), vãos novos do i08b, Fios_LN da cena + i08b,
# ramais RE; mais os vãos novos do i08c (i08c_plano.json). Poste sem fio = grau 0. Saída: censo_final.txt.
import json, os, re, collections
import censo
from base import trs, gos, caminho, ativo
AQUI = os.path.dirname(os.path.abspath(__file__))
alvo = json.load(open(os.path.join(AQUI, "i08_alvo.json")))["vaos"]
NB = json.load(open(os.path.join(AQUI, "i08b_novos.json"), encoding="utf-8")); NL = json.load(open(os.path.join(AQUI, "i08b_ln.json"), encoding="utf-8"))
C = json.load(open(os.path.join(AQUI, "i08c_plano.json"), encoding="utf-8"))
grau = collections.Counter()
for a, b in censo.VAOS_GLB:
    n = censo.nome(a, b)
    if n in censo.fora_v: continue
    if n in censo.com_malha or n in alvo: grau[f"Poste_RE_{a:04d}"] += 1; grau[f"Poste_RE_{b:04d}"] += 1
for i, r in enumerate(censo.R["ramais"]):
    n = f"Ramal_RE_{i:04d}"
    if n in censo.ram_malha and n not in censo.fora_r: grau[f"Poste_RE_{r['de']:04d}"] += 1
for v in NB["novos"]: grau[f"Poste_RE_{v['a']:04d}"] += 1; grau[f"Poste_RE_{v['b']:04d}"] += 1
ln = []
for ti, (g, fa, M) in trs.items():
    c = caminho(ti)
    m = re.search(r"Bairro_LajeNova/PosteEnergia_LN_(\d+)$", c)
    if m and ativo(ti): ln.append(f"PosteEnergia_LN_{int(m.group(1)):03d}")
    m = re.search(r"Bairro_LajeNova/Fios_LN_(\d+)_(\d+)$", c)
    if m and ativo(ti): grau[f"PosteEnergia_LN_{int(m.group(1)):03d}"] += 1; grau[f"PosteEnergia_LN_{int(m.group(2)):03d}"] += 1
for v in NL["novos"]: grau[f"PosteEnergia_LN_{v['a']:03d}"] += 1; grau[f"PosteEnergia_LN_{v['b']:03d}"] += 1
# ramal da LN (ponta a ≤ 2,5 m) conta como fio, como no candidatos_ln.py
for n in NL["postes_sem_fio_antes"]:
    pass
antes_c = [f"Poste_RE_{i:04d}" for i in C["sem_re"]] + [f"PosteEnergia_LN_{i:03d}" for i in C["sem_ln"]]
sem_antes = set(antes_c)
for v in C["novos_vaos"]: grau[v["a"]] += 1; grau[v["b"]] += 1
novos = [(f"Poste_RE_{p['id']:04d}" if p["rede"] == "RE" else f"PosteEnergia_LN_{p['id']:03d}") for p in C["novos_postes"]]
todos = [f"Poste_RE_{i:04d}" for i in range(len(censo.P))] + ln + novos
sem_depois = [n for n in todos if grau[n] == 0 and (n in sem_antes or n in novos)]
with open(os.path.join(AQUI, "censo_final.txt"), "w", encoding="utf-8") as f:
    f.write(f"postes de energia: RE {len(censo.P)} + LN {len(ln)} + novos I08c {len(novos)}\n")
    f.write(f"sem fio ANTES do I08c (depois do I08 + I08b): {len(antes_c)} {antes_c}\n")
    f.write(f"sem fio DEPOIS do I08c: {len(sem_depois)} {sem_depois}\n")
    f.write(f"postes novos I08c com fio: {sum(1 for n in novos if grau[n] > 0)}/{len(novos)}\n")
print(open(os.path.join(AQUI, "censo_final.txt"), encoding="utf-8").read())
