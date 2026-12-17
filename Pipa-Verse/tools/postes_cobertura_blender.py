# Cobertura da rede elétrica: toda casa a <= 18 m de um poste. Casas sem poste perto ganham um poste novo (modelo GLB) no
# ponto livre que cobre mais casas descobertas: >= 0,9 m de qualquer parede, >= 11 m de outro poste, sobre chão/patamar.
# Braço da luminária para o lado mais livre. Depois: tools/fios_v2_blender.py refaz a rede. Roda via tools/bl.sh.
import bpy, json, math, os, time, random, numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

T0 = time.time(); random.seed(11)
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; T = os.path.join(RAIZ, "tools")
ALTURA = 9.0; RAIO = 18.0; MIN_POSTE = 11.0
BL = [b for b in json.load(open(os.path.join(T, "blocos_colisao.json"), encoding="utf-8-sig")) if b["n"] != "Cuboid_0" and max(b["sx"], b["sz"]) < 15 and b["sy"] < 30]
BD = {b["n"]: b for b in BL}
BX = np.array([b["x"] for b in BL]); BZ = np.array([b["z"] for b in BL]); BSX = np.array([b["sx"] for b in BL]); BSZ = np.array([b["sz"] for b in BL])
BA = np.radians(np.array([b["yaw"] for b in BL])); CA = np.cos(BA); SA = np.sin(BA)
def dentro(x, y, margem=0.0):
    dx = x - BX; dz = y - BZ; lx = dx * CA - dz * SA; lz = dx * SA + dz * CA
    return bool(((np.abs(lx) <= BSX / 2 + margem) & (np.abs(lz) <= BSZ / 2 + margem)).any())
dg = bpy.context.evaluated_depsgraph_get()
arv = {n: BVHTree.FromObject(bpy.data.objects[n], dg) for n in ("Morro_miolo", "Morro_anel", "inst24_1_tri_pedra_fff4e0_1_1_n")}
def chao(x, y):
    melhor = None
    for n, t in arv.items():
        h = t.ray_cast(Vector((x, y, 600)), Vector((0, 0, -1)))
        if h[0] is not None and (melhor is None or h[0].z > melhor): melhor = h[0].z
    return melhor
# casas (pé + ponto de referência = centro dos blocos do pé)
casas = []
for col in bpy.data.collections["Casas"].children:
    e = next((o for o in col.objects if o.type == 'EMPTY'), None)
    if not e or not e.get("blocos"): continue
    bl = [BD[b] for b in e["blocos"].split(",") if b in BD]
    if not bl or max(max(b["sx"], b["sz"]) for b in bl) < 2.5: continue      # degraus da escadaria de rua nao sao casas
    if max(b["y"] + b["sy"] / 2 for b in bl) - min(b["y"] - b["sy"] / 2 for b in bl) < 2.2: continue   # unidades baixas (degraus) tambem nao
    piso = min(b["y"] - b["sy"] / 2 for b in bl); pe = [b for b in bl if b["y"] - b["sy"] / 2 < piso + 0.3]
    casas.append({"nome": col.name, "x": float(np.mean([b["x"] for b in pe])), "y": float(np.mean([b["z"] for b in pe])), "piso": piso})
postes = [(o, float(o["poste_xy"][0]), float(o["poste_xy"][1])) for o in bpy.data.objects if o.name.startswith("Poste_") and o.get("topo") is not None]
PX = [(x, y) for _, x, y in postes]
def coberta(c): return any(math.hypot(c["x"] - x, c["y"] - y) <= RAIO for x, y in PX)
sem = [c for c in casas if not coberta(c)]
print(f"casas: {len(casas)}; sem poste a {RAIO:.0f} m: {len(sem)}; postes existentes: {len(postes)}")
meshes = {k: bpy.data.meshes.get(k) for k in ("PosteGLB_Simples", "PosteGLB_ComCaixa")}
ref = meshes["PosteGLB_Simples"]
co = np.empty(len(ref.vertices) * 3, np.float32); ref.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
alto = co[co[:, 2] > 0.6 * ALTURA]; k = np.argmax(np.hypot(alto[:, 0], alto[:, 1])); braco = math.atan2(alto[k, 1], alto[k, 0])
col_rua = bpy.data.collections["Rua"]; cid = bpy.data.objects["Cidade_original"]
n0 = len(postes); novos = []
while sem:
    c = sem[0]; melhor = None
    for rr in np.arange(2.0, 16.01, 1.0):
        for ang in np.arange(0, 360, 15):
            nx = c["x"] + rr * math.cos(math.radians(ang)); ny = c["y"] + rr * math.sin(math.radians(ang))
            if dentro(nx, ny, 0.9): continue
            if any(math.hypot(nx - x, ny - y) < MIN_POSTE for x, y in PX): continue
            z = chao(nx, ny)
            if z is None or abs(z - c["piso"]) > 3.5: continue
            cobre = sum(1 for s in sem if math.hypot(s["x"] - nx, s["y"] - ny) <= RAIO)
            custo = -cobre * 10 + rr
            if melhor is None or custo < melhor[0]: melhor = (custo, nx, ny, z, cobre)
        if melhor is not None and melhor[4] >= 3: break
    if melhor is None:
        print("  sem lugar para poste perto de", c["nome"]); sem.pop(0); continue
    _, nx, ny, z, cobre = melhor
    # braço para o lado mais livre
    mb = None
    for ang in np.arange(0, 360, 22.5):
        rad = math.radians(ang); d = 0.0
        for dd in np.arange(1.0, 30.01, 1.0):
            if dentro(nx + dd * math.cos(rad), ny + dd * math.sin(rad), 0.3): break
            d = dd
        if mb is None or d > mb[0]: mb = (d, rad)
    i = len(postes) + 1; nome = f"Poste_{i:02d}"
    me = meshes["PosteGLB_ComCaixa"] if i % 6 == 2 else meshes["PosteGLB_Simples"]
    ob = bpy.data.objects.new(nome, me); col_rua.objects.link(ob); ob.parent = cid
    ob.matrix_world = Matrix.Translation((nx, ny, z)) @ Matrix.Rotation(mb[1] - braco, 4, 'Z')
    ob["poste_xy"] = [nx, ny]; ob["topo"] = z + ALTURA; ob["yaw"] = mb[1] - braco; ob["braco"] = mb[1]
    postes.append((ob, nx, ny)); PX.append((nx, ny)); novos.append((nome, round(nx, 1), round(ny, 1), cobre))
    sem = [s for s in sem if not coberta(s)]
print(f"postes novos: {len(novos)} (total {len(postes)}); casas ainda sem poste: {sum(1 for c in casas if not coberta(c))} ({time.time()-T0:.1f}s)")
bpy.ops.wm.save_mainfile(); print("ok")
