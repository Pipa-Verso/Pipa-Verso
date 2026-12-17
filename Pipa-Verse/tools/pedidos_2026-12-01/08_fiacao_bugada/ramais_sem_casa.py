# Item 8 (01/12/2026) — SÓ LEITURA. Ramal RE (poste -> parede) que hoje chega no NADA ("fio curto pendurado descendo do poste").
# Ponta do ramal na parede = rede_nova.json "ramais"[i]["ate"] (x, z do Unity; gerador gerar_rede_blender.py etapa_ramais).
# Alvo de 19/10 = objetos de cena_objs.json (pegadas de 19/10, mesma época do gerador) a <= 0,6 m da ponta.
# Hoje = ReeloCity.unity lida do disco pelo L02 (02_postes_duplicados/cena02.pkl, 01/12 16:25): o objeto-alvo ainda existe ATIVO
# com o mesmo nome e o mesmo pai? Ramal presente = Ramal_RE_NNNN nas cenas Perto da build b20 (WebGerado, 01/12).
import json, pickle, re, glob, os, math, collections, sys
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-01/02_postes_duplicados")
import base02 as B   # só leitura do cena02.pkl do L02

R = json.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/energia/cidade/rede_nova.json", encoding="utf-8"))
OBJ = json.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/energia/cidade/cena_objs.json", encoding="utf-8"))
SC = r"D:/Pipa Verse/PipaVerse-Web/Assets/WebGerado/Setores/Cenas"

presentes = set()
for f in glob.glob(os.path.join(SC, "Perto_*.unity")):
    for m in re.finditer(r"m_Name: Ramal_RE_(\d+)\n", open(f, encoding="utf-8", errors="replace").read()):
        presentes.add(int(m.group(1)))

def dist_seg(p, a, b):
    ax, ay = a; bx, by = b; px, py = p
    dx, dy = bx - ax, by - ay; L = dx * dx + dy * dy
    t = 0 if L == 0 else max(0, min(1, ((px - ax) * dx + (py - ay) * dy) / L))
    return math.hypot(ax + t * dx - px, ay + t * dy - py)
def dist_pe(p, pe):
    return min(dist_seg(p, pe[i], pe[(i + 1) % len(pe)]) for i in range(len(pe)))

# hoje: (nome, último pai) de todo GameObject ATIVO
hoje = collections.Counter()
for ti in list(B.trs.keys()) + list(B.strip_tr.keys()):
    try:
        if not B.ativo(ti): continue
        c = B.caminho(ti).split("/")
        hoje[(c[-1], c[-2] if len(c) > 1 else "")] += 1
    except Exception:
        pass

sem, com, sem_alvo = [], 0, []
for i, r in enumerate(R["ramais"]):
    if i not in presentes: continue
    p = r["ate"]
    alvos = [o for o in OBJ if dist_pe(p, o["pe"]) <= 0.6 and o["y1"] > 2.5]
    if not alvos: sem_alvo.append(i); continue
    vivos = [o for o in alvos if hoje.get((o["n"], o["c"].split("/")[-1]), 0) > 0]
    if vivos: com += 1
    else: sem.append((i, r["de"], p, sorted({o["c"] + "/" + o["n"] for o in alvos})[:3]))

print(f"ramais RE presentes na build b20: {len(presentes)} (de {len(R['ramais'])} planejados em 19/10)")
print(f"  com o objeto-alvo de 19/10 ainda ATIVO hoje (mesmo nome e pai): {com}")
print(f"  SEM o objeto-alvo hoje (ponta na parede que não existe mais = fio pendurado no nada): {len(sem)}")
print(f"  sem objeto de 19/10 a <= 0,6 m da ponta (não julgado): {len(sem_alvo)}")
for i, de, p, a in sem:
    print(f"   Ramal_RE_{i:04d}  poste Poste_RE_{de:04d}  ponta (x {p[0]:.1f}; z {p[1]:.1f})  alvo 19/10: {a}")
