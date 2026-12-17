# FASE 6b — canteiros: remove os arbustos de cilindro e os arbustos escuros da mata; planta as espécies do mapa aprovado
# (PlantaGLB_* do 02_correcoes_0310) sobre a terra de cada canteiro e nos terraços do fundo.
import bpy, bmesh, random, math
rnd = random.Random(21)
ESPECIES = [("PlantaGLB_dypsis", 1.0, 1.4), ("PlantaGLB_strelitzia_lite", 0.9, 1.2), ("PlantaGLB_yucca_lite", 1.0, 1.3),
            ("PlantaGLB_monstera_lite", 2.2, 3.0), ("PlantaGLB_fejka", 2.0, 2.8)]
ESPECIES = [e for e in ESPECIES if bpy.data.meshes.get(e[0])]
col = bpy.data.collections["09_Paisagismo"]; pai = bpy.data.objects["Paisagismo"]
for o in list(bpy.data.objects):
    if o.name.startswith(("Planta_", "Arbusto_")): bpy.data.objects.remove(o, do_unlink=True)
bpy.context.view_layer.update()
n_plant = 0


def plantar(x, y, z, escala_extra=1.0):
    global n_plant
    nome, s0, s1 = rnd.choice(ESPECIES)
    ob = bpy.data.objects.new(f"Planta_{n_plant:04d}", bpy.data.meshes[nome]); col.objects.link(ob)
    s = rnd.uniform(s0, s1) * escala_extra
    H = max(v.co.z for v in ob.data.vertices)
    ob.scale = (s, s, s); ob.rotation_euler = (0, 0, rnd.uniform(0, 6.283)); ob.location = (x, y, z - 0.30 * H * s)   # vaso enterrado
    ob.parent = pai; ob.matrix_parent_inverse = pai.matrix_world.inverted()
    n_plant += 1


canteiros = [o for o in bpy.data.objects if o.type == 'MESH' and "Canteiro" in o.name]
for o in canteiros:
    me = o.data
    nomes = [m.name if m else "" for m in me.materials]
    idx_folha = {i for i, n in enumerate(nomes) if n.startswith("folha")}
    idx_terra = {i for i, n in enumerate(nomes) if n == "terra"}
    bm = bmesh.new(); bm.from_mesh(me)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index in idx_folha], context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    terra = [f for f in bm.faces if f.material_index in idx_terra and f.normal.z > 0.9]
    bm.to_mesh(me);
    mw = o.matrix_world
    for f in terra:
        vs = [mw @ v.co for v in f.verts]
        x0, x1 = min(v.x for v in vs), max(v.x for v in vs); y0, y1 = min(v.y for v in vs), max(v.y for v in vs); z = max(v.z for v in vs)
        area = (x1 - x0) * (y1 - y0)
        tem_palma = any(p.name.startswith("Palmeira_") and x0 <= p.matrix_world.translation.x <= x1 and y0 <= p.matrix_world.translation.y <= y1
                        for p in bpy.data.objects if p.name.startswith("Palmeira_"))
        if tem_palma and area < 4.0: continue          # vaso de palmeira: só a palmeira
        n = max(1, int(area / 1.6))
        for i in range(n):
            px, py = rnd.uniform(x0 + 0.35, x1 - 0.35), rnd.uniform(y0 + 0.35, y1 - 0.35)
            plantar(px, py, z)
    bm.free()
# terraços do fundo e base das escadas do pátio/apoio (onde havia arbustos da mata)
import sys
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\arena")
from arena_lib import CAMPO_A, CAMPO_B, PLAT, CALC_Z
from arena_arco import ponto_arco
for g in range(82, 99, 2):
    if 87 < g < 93: continue
    for k in range(4):
        p = ponto_arco(CAMPO_A, CAMPO_B, g + rnd.uniform(-0.6, 0.6), 11.5 + k * 3.0 + rnd.uniform(-0.6, 0.6))
        plantar(p.x, p.y, PLAT + (k + 1) * 0.75 + 0.06)
for x in (-97.5, 97.5):
    for y in (-67.5, -70.5):
        plantar(x, y, CALC_Z)
print("canteiros", len(canteiros), "plantas", n_plant)
