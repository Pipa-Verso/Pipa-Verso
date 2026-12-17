# L02: vãos de energia que estão na cena HOJE (RE + LN + Vila) e planta da Laje Nova com as duas redes sobrepostas.
# RE: vãos do RE_Fiacao.glb com malha - T12/T12b + 46 do I08 + I08b + I08c (mesma conta do censo_final do i08).
# LN/Vila: objetos Fios_LN_a_b / Fios_aa_bb ativos na cena (cena02.pkl).
import os, sys, json, re, collections
AQUI = os.path.dirname(os.path.abspath(__file__))
I08 = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-29/i08_postes_fio"
os.chdir(I08); sys.path.insert(0, I08)
import censo
alvo = json.load(open("i08_alvo.json"))["vaos"]; NB = json.load(open("i08b_novos.json", encoding="utf-8"))
NL = json.load(open("i08b_ln.json", encoding="utf-8")); PC = json.load(open("i08c_plano.json", encoding="utf-8"))
os.chdir(AQUI); sys.path.remove(I08); sys.path.insert(0, AQUI)
for k in [k for k in sys.modules if k == "base"]: del sys.modules[k]
from base02 import trs, gos, caminho, ativo, nome_go, pai
P = {p["nome"]: p for p in json.load(open("postes.json", encoding="utf-8"))}
V = []   # (a, b, rede)
for a, b in censo.VAOS_GLB:
    n = censo.nome(a, b)
    if n in censo.fora_v: continue
    if n in censo.com_malha or n in alvo: V.append((f"Poste_RE_{a:04d}", f"Poste_RE_{b:04d}", "RE"))
for v in NB["novos"]: V.append((f"Poste_RE_{v['a']:04d}", f"Poste_RE_{v['b']:04d}", "RE_I08b"))
for v in PC["novos_vaos"]: V.append((v["a"], v["b"], "I08c"))
for ti in trs:
    n = nome_go(ti)
    m = re.match(r"Fios_LN_(\d+)_(\d+)$", n)
    if m and ativo(ti): V.append((f"PosteEnergia_LN_{int(m.group(1)):03d}", f"PosteEnergia_LN_{int(m.group(2)):03d}", "LN"))
for v in NL["novos"]: V.append((f"PosteEnergia_LN_{v['a']:03d}", f"PosteEnergia_LN_{v['b']:03d}", "LN_I08b"))
# Vila: Fios_aa_bb = vão entre Poste_aa e Poste_bb? (conferir nomes)
vila = [nome_go(ti) for ti in trs if re.match(r"Fios_\d+_\d+", nome_go(ti)) and "Vila_Fiacao" in caminho(ti) and ativo(ti)]
c = collections.Counter(r for *_, r in V)
falta = sorted({x for a, b, r in V for x in (a, b) if x not in P})
out = open("rede_hoje.txt", "w", encoding="utf-8")
def w(*a): print(*a); print(*a, file=out)
w("vãos de energia na cena hoje:", dict(c), "| Vila (objetos Fios_ da Vila_Fiacao):", len(vila))
w("pontas sem poste achado:", falta)
json.dump(V, open("vaos_hoje.json", "w"), indent=0)
# ---- planta da Laje Nova ----
import matplotlib; matplotlib.use("Agg"); import matplotlib.pyplot as plt
x0, x1, z0, z1 = -135, 120, 255, 400
fig, ax = plt.subplots(figsize=(17, 10), dpi=110)
cor = {"RE": "#1f6fd1", "RE_I08b": "#1f6fd1", "I08c": "#f08c00", "LN": "#d12f2f", "LN_I08b": "#d12f2f"}
for a, b, r in V:
    if a in P and b in P:
        pa, pb = P[a], P[b]
        if x0 <= pa["x"] <= x1 and z0 <= pa["z"] <= z1: ax.plot([pa["x"], pb["x"]], [pa["z"], pb["z"]], color=cor[r], lw=1.4, alpha=.8)
mk = {"RE": ("o", "#1f6fd1"), "RE_I08c": ("s", "#f08c00"), "LN_antiga": ("^", "#d12f2f"), "LN_I08c": ("s", "#f08c00"), "luz": ("x", "#777")}
for p in P.values():
    if x0 <= p["x"] <= x1 and z0 <= p["z"] <= z1 and p["classe"] in mk:
        m_, c_ = mk[p["classe"]]; ax.scatter(p["x"], p["z"], marker=m_, c=c_, s=46, zorder=3)
        ax.annotate(re.sub(r"PosteEnergia_|Poste_", "", p["nome"]), (p["x"], p["z"]), fontsize=6.5, xytext=(3, 3), textcoords="offset points")
ax.set_aspect("equal"); ax.set_xlim(x0, x1); ax.set_ylim(z0, z1); ax.grid(alpha=.25)
ax.set_title("Laje Nova HOJE (cena fonte 30/11): vermelho = rede ANTIGA LN (46 postes) | azul = rede NOVA RE (19/10) | laranja = acrescentados I08c (30/11)")
ax.set_xlabel("x Unity (m)"); ax.set_ylabel("z Unity (m)")
fig.tight_layout(); fig.savefig("planta_laje_nova_hoje.png"); out.close()
