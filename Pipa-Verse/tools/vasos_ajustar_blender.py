# Ajuste dos vasos (03/10): apaga os fora da área construída (|x|>86 ou y<-111 ou y>58), empurra os que ficaram dentro de
# prédio para fora da parede mais próxima (+0,4 m) e assenta todos no chão (ou no telhado do prédio dono). Roda via tools/bl.sh.
import bpy, os, math, time, collections
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
T0 = time.time(); T = r"D:\Pipa Verse\Pipa-Verse\tools"
exec(open(os.path.join(T, "predio_api.py"), encoding="utf-8").read())
vl = bpy.context.view_layer; vl.update()
dg = bpy.context.evaluated_depsgraph_get()
arv = {n: BVHTree.FromObject(bpy.data.objects[n], dg) for n in ("Morro_miolo", "Morro_anel", "inst24_1_tri_pedra_fff4e0_1_1_n")}
def chao(x, y):
    m = None
    for t in arv.values():
        h = t.ray_cast(Vector((x, y, 600)), Vector((0, 0, -1)))
        if h[0] is not None and (m is None or h[0].z > m): m = h[0].z
    return m
P = predios(); BL = todos_blocos()
def bloco_em(x, y, z):
    for b in BL:
        if z < b["y"] - b["sy"] / 2 - 0.2 or z > b["y"] + b["sy"] / 2 - 0.3: continue
        a = math.radians(b["yaw"]); dx, dz = x - b["x"], y - b["z"]
        lx = dx * math.cos(a) - dz * math.sin(a); lz = dx * math.sin(a) + dz * math.cos(a)
        if abs(lx) <= b["sx"] / 2 - 0.1 and abs(lz) <= b["sz"] / 2 - 0.1: return b, lx, lz, a
    return None
vs = [o for o in bpy.data.objects if o.type == 'EMPTY' and o.name.startswith("Vaso_")]
apag = 0; emp = 0; ass = 0; falha = 0
for v in vs:
    p = v.matrix_world.translation
    if abs(p.x) > 86 or p.y < -111 or p.y > 58:
        for c in list(v.children_recursive): bpy.data.objects.remove(c)
        bpy.data.objects.remove(v); apag += 1; continue
    x, y, z = p.x, p.y, p.z
    r = bloco_em(x, y, z + 0.3)
    if r:   # dentro de prédio: sai pela face mais próxima
        b, lx, lz, a = r
        cand = [(b["sx"] / 2 - lx, (1, 0)), (b["sx"] / 2 + lx, (-1, 0)), (b["sz"] / 2 - lz, (0, 1)), (b["sz"] / 2 + lz, (0, -1))]
        d, (ux, uz) = min(cand); d += 0.5
        x += (ux * math.cos(a) + uz * math.sin(a)) * d; y += (-ux * math.sin(a) + uz * math.cos(a)) * d; emp += 1
        if bloco_em(x, y, z + 0.3): falha += 1
    # altura: telhado do dono, ou chão
    dono = v.parent if v.parent and v.parent.get("topo") is not None else None
    if dono and abs(z - dono["topo"]) < 0.8: zn = dono["topo"]
    else:
        zc = chao(x, y); zn = zc if zc is not None else z
        if dono and dono["piso"] + 1.5 < z < dono["topo"] - 0.5: zn = z      # laje intermediária
    filhos = [(c, c.matrix_world.copy()) for c in v.children]
    d = Vector((x - p.x, y - p.y, zn - z))
    if d.length > 0.01:
        mw = v.matrix_world.copy(); mw.translation += d; v.matrix_world = mw
        for c, m in filhos: m.translation += d; c.matrix_world = m
        ass += 1
vl.update()
print(f"vasos apagados fora da área: {apag}; empurrados para fora de prédio: {emp} (ainda dentro: {falha}); reposicionados/assentados: {ass}; restam {sum(1 for o in bpy.data.objects if o.type == 'EMPTY' and o.name.startswith('Vaso_'))} ({time.time()-T0:.0f}s)")
bpy.ops.wm.save_mainfile(); print("salvo")
