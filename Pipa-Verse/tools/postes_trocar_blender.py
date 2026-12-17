# Troca todos os postes (PosteLuz_nn, recortados da cidade) pelo modelo Elementos Cenario/Postes/brazilian_streetlight.glb
# (Sketchfab, cacatua, CC-BY-4.0). Duas variantes no GLB: "Poste" e "PosteComCaixa" (com caixa de transformador).
# Altura do modelo 33,96 unidades -> escala para 9 m. Braço da luminária vira para o lado mais livre (sem casa) de cada poste.
# Fiação antiga (coleção Fiacao) é apagada: tools/fios_v2_blender.py refaz presa nos postes novos. Roda via tools/bl.sh.
import bpy, json, math, os, time, numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

T0 = time.time()
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; T = os.path.join(RAIZ, "tools")
GLB = os.path.join(RAIZ, "Elementos Cenario", "Postes", "brazilian_streetlight.glb")
ALTURA = 9.0
BL = [b for b in json.load(open(os.path.join(T, "blocos_colisao.json"), encoding="utf-8-sig")) if b["n"] != "Cuboid_0" and max(b["sx"], b["sz"]) < 15 and b["sy"] < 30]
BX = np.array([b["x"] for b in BL]); BZ = np.array([b["z"] for b in BL]); BSX = np.array([b["sx"] for b in BL]); BSZ = np.array([b["sz"] for b in BL])
BA = np.radians(np.array([b["yaw"] for b in BL])); CA = np.cos(BA); SA = np.sin(BA)
def dentro(x, y, margem=0.0):
    dx = x - BX; dz = y - BZ; lx = dx * CA - dz * SA; lz = dx * SA + dz * CA
    return bool(((np.abs(lx) <= BSX / 2 + margem) & (np.abs(lz) <= BSZ / 2 + margem)).any())
sc = bpy.context.scene; vl = bpy.context.view_layer
dg = bpy.context.evaluated_depsgraph_get()
arv = {n: BVHTree.FromObject(bpy.data.objects[n], dg) for n in ("Morro_miolo", "Morro_anel", "inst24_1_tri_pedra_fff4e0_1_1_n")}
def chao(x, y):
    melhor = None
    for n, t in arv.items():
        h = t.ray_cast(Vector((x, y, 600)), Vector((0, 0, -1)))
        if h[0] is not None and (melhor is None or h[0].z > melhor): melhor = h[0].z
    return melhor if melhor is not None else 0.0

# ---------------------------------------------------------------- 1) importa o GLB e extrai as duas malhas em espaço de mundo
for me in list(bpy.data.meshes):
    if me.name.startswith("PosteGLB_") and me.users == 0: bpy.data.meshes.remove(me)
antes = set(bpy.data.objects)
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in a.regions if x.type == 'WINDOW'][0]
with bpy.context.temp_override(window=w, area=a, region=r):
    bpy.ops.import_scene.gltf(filepath=GLB)
vl.update()
novos = [o for o in bpy.data.objects if o not in antes]
malhas = {}
for o in novos:
    if o.type != 'MESH': continue
    me = o.data.copy(); me.transform(o.matrix_world); me.name = "PosteGLB_" + ("ComCaixa" if len(me.vertices) > 400 else "Simples")
    malhas[me.name] = me
for o in novos: bpy.data.objects.remove(o)
for me in list(bpy.data.meshes):
    if me.users == 0 and not me.name.startswith("PosteGLB_"): bpy.data.meshes.remove(me)
print("malhas do GLB:", {k: (len(v.vertices), len(v.polygons)) for k, v in malhas.items()})
# altura, escala e direção do braço (vértices altos mais afastados do eixo)
ref = malhas["PosteGLB_Simples"]
co = np.empty(len(ref.vertices) * 3, np.float32); ref.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
H = co[:, 2].max() - co[:, 2].min(); S = ALTURA / H
alto = co[co[:, 2] > co[:, 2].min() + 0.6 * H]
k = np.argmax(np.hypot(alto[:, 0], alto[:, 1])); braco = math.atan2(alto[k, 1], alto[k, 0])
# base no chão e eixo em (0,0): desloca as malhas para a base do tronco ficar em 0
eixo_xy = co[co[:, 2] < co[:, 2].min() + 0.05 * H][:, :2].mean(axis=0)
for me in malhas.values():
    me.transform(Matrix.Translation((-eixo_xy[0], -eixo_xy[1], -co[:, 2].min())) ); me.transform(Matrix.Scale(S, 4))
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
print(f"altura do modelo {H:.2f} -> escala {S:.4f}; braço aponta para {math.degrees(braco):.0f}° (antes de girar)")

# ---------------------------------------------------------------- 2) substitui cada PosteLuz
velhos = sorted([o for o in bpy.data.objects if o.name.startswith("PosteLuz_")], key=lambda o: o.name)
col_rua = bpy.data.collections.get("Rua"); cid = bpy.data.objects["Cidade_original"]
mat = bpy.data.materials.get("Poste")
info = []
for i, v in enumerate(velhos):
    x, y = v["poste_xy"]; z = chao(x, y)
    # lado mais livre: 16 direções, distância até encostar em casa (máx 30 m)
    melhor = None
    for ang in np.arange(0, 360, 22.5):
        rad = math.radians(ang); d = 0.0
        for dd in np.arange(1.0, 30.01, 1.0):
            if dentro(x + dd * math.cos(rad), y + dd * math.sin(rad), 0.3): break
            d = dd
        pref = 0.5 if abs(ang - 90) < 1 else 0.0           # empate: prefere a rua (+Y)
        if melhor is None or d + pref > melhor[0]: melhor = (d + pref, rad)
    yaw = melhor[1] - braco
    nome = f"Poste_{i + 1:02d}"
    me = malhas["PosteGLB_ComCaixa"] if i % 6 == 2 else malhas["PosteGLB_Simples"]
    ob = bpy.data.objects.new(nome, me); col_rua.objects.link(ob); ob.parent = cid
    ob.matrix_world = Matrix.Translation((x, y, z)) @ Matrix.Rotation(yaw, 4, 'Z')
    ob["poste_xy"] = [x, y]; ob["topo"] = z + ALTURA; ob["yaw"] = yaw; ob["braco"] = melhor[1]
    info.append((nome, round(x, 1), round(y, 1), round(z, 2), round(math.degrees(melhor[1]))))
    bpy.data.objects.remove(v)
for me in list(bpy.data.meshes):
    if me.users == 0 and me.name.startswith("PosteLuz"): bpy.data.meshes.remove(me)
# fiação antiga sai (fios_v2 refaz)
col_f = bpy.data.collections.get("Fiacao")
if col_f:
    for o in list(col_f.objects): bpy.data.objects.remove(o)
print(f"postes trocados: {len(info)}; ex.: {info[:4]} ({time.time()-T0:.1f}s)")
bpy.ops.wm.save_mainfile(); print("ok")
