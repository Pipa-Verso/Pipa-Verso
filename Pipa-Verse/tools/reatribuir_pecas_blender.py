# Reatribui cada peça (malha) ao prédio cujo volume de blocos contém o centro dela. Corrige a atribuição errada do organizador
# antigo (laje/parede do vizinho pendurada na casa errada). Peças fora de qualquer bloco ficam onde estão. Roda via tools/bl.sh.
import bpy, os, math, time, collections
from mathutils import Vector
T0 = time.time(); T = r"D:\Pipa Verse\Pipa-Verse\tools"
exec(open(os.path.join(T, "predio_api.py"), encoding="utf-8").read())
vl = bpy.context.view_layer; vl.update(); P = predios()
def contem(bl, x, y, z, m):
    for b in bl:
        if z < b["y"] - b["sy"] / 2 - m or z > b["y"] + b["sy"] / 2 + m: continue
        a = math.radians(b["yaw"]); dx, dz = x - b["x"], y - b["z"]; lx = dx * math.cos(a) - dz * math.sin(a); lz = dx * math.sin(a) + dz * math.cos(a)
        if abs(lx) <= b["sx"] / 2 + m and abs(lz) <= b["sz"] / 2 + m: return True
    return False
mov = collections.Counter(); n = 0
for p in P:
    for c in list(p["e"].children):
        if c.type != 'MESH' or c.name.startswith(("Ramal", "Toldo")) or c.data.name.startswith(("AbGLB_", "CaixaGLB")): continue
        pts = [c.matrix_world @ Vector(v) for v in c.bound_box]; cx = sum(q.x for q in pts) / 8; cy = sum(q.y for q in pts) / 8; cz = sum(q.z for q in pts) / 8
        if contem(p["blocos"], cx, cy, cz, 0.5): continue
        dono = next((q for q in P if q is not p and contem(q["blocos"], cx, cy, cz, 0.3)), None)
        if dono is None: continue
        mw = c.matrix_world.copy()
        for cc in list(c.users_collection): cc.objects.unlink(c)
        dono["col"].objects.link(c); c.parent = dono["e"]; c.matrix_world = mw
        c.name = c.name.replace(p["nome"] + "_", dono["nome"] + "_", 1); n += 1; mov[c.name.split("_")[-1].rstrip("0123456789.")] += 1
vl.update(); print(f"peças reatribuídas ao prédio certo: {n} {dict(mov)} ({time.time()-T0:.0f}s)"); bpy.ops.wm.save_mainfile(); print("salvo")
