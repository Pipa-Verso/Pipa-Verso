# Assenta cada caixa d'água (CaixaGLB, uma por casa) DENTRO do telhado por geometria: o centro e 8 pontos no raio da caixa
# (+0,15 m) têm que acertar, com raio para baixo, uma face da própria casa na altura do telhado (±0,15 m) — platibanda,
# quina e terraços mais baixos reprovam. Procura em grade de 0,5 m sobre os blocos da casa (do mais alto ao mais baixo),
# escolhendo o ponto válido mais perto da posição atual. Roda via tools/bl.sh.
import bpy, json, math, os, time, random, collections
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

T0 = time.time(); random.seed(21)
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; T = os.path.join(RAIZ, "tools"); PASTA = os.path.join(T, "fila_blender")
B = {b["n"]: b for b in json.load(open(os.path.join(T, "blocos_colisao.json"), encoding="utf-8-sig"))}
dg = bpy.context.evaluated_depsgraph_get()
me_c = bpy.data.meshes["CaixaGLB"]
co = np.empty(len(me_c.vertices) * 3, np.float32); me_c.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
DIAM = max(co[:, 0].max() - co[:, 0].min(), co[:, 1].max() - co[:, 1].min())
ok_n = 0; mov = 0; falha = []
for col in bpy.data.collections["Casas"].children:
    cx = [o for o in col.objects if o.type == 'MESH' and o.data.name == "CaixaGLB"]
    if not cx: continue
    e = next((o for o in col.objects if o.type == 'EMPTY'), None)
    bl = [B[b] for b in e["blocos"].split(",") if b in B] if e and e.get("blocos") else []
    tank = cx[0]; d = DIAM * tank.matrix_world.to_scale().x; r = d / 2 + 0.15
    partes = [o for o in col.objects if o.type == 'MESH' and o is not tank and not o.data.name.startswith(("PlantaGLB_", "CaixaGLB")) and "Escada" not in o.name]
    arv = [BVHTree.FromObject(o, dg) for o in partes if len(o.data.polygons)]
    def telhado(x, y, ztopo):
        melhor = None
        for t in arv:
            h = t.ray_cast(Vector((x, y, ztopo + 6.0)), Vector((0, 0, -1)), 12.0)
            if h[0] is not None and (melhor is None or h[0].z > melhor): melhor = h[0].z
        return melhor
    def valido(x, y, ztopo):
        for k in range(9):
            px, py = (x, y) if k == 8 else (x + r * math.cos(k * math.pi / 4), y + r * math.sin(k * math.pi / 4))
            z = telhado(px, py, ztopo)
            if z is None or abs(z - ztopo) > 0.15: return False
        return True
    p0 = tank.matrix_world.translation.copy()
    if valido(p0.x, p0.y, p0.z): ok_n += 1; continue
    blocos = sorted([b for b in bl if max(b["sx"], b["sz"]) > 3.5] or bl, key=lambda b: -(b["y"] + b["sy"] / 2))
    achou = None
    for b in blocos:
        ztopo = b["y"] + b["sy"] / 2; a = math.radians(b["yaw"])
        cands = []
        for lx in np.arange(-b["sx"] / 2 + r, b["sx"] / 2 - r + 1e-6, 0.5):
            for lz in np.arange(-b["sz"] / 2 + r, b["sz"] / 2 - r + 1e-6, 0.5):
                x = b["x"] + lx * math.cos(a) + lz * math.sin(a); y = b["z"] - lx * math.sin(a) + lz * math.cos(a)
                cands.append((math.hypot(x - p0.x, y - p0.y), x, y))
        for _, x, y in sorted(cands):
            zt = telhado(x, y, ztopo)
            if zt is None or abs(zt - ztopo) > 0.3: continue
            if valido(x, y, zt): achou = (x, y, zt); break
        if achou: break
    if achou is None:
        falha.append(col.name); continue
    x, y, zt = achou; rot = tank.matrix_world.to_euler().z; s = tank.matrix_world.to_scale().x
    tank.matrix_world = Matrix.Translation((x, y, zt)) @ Matrix.Rotation(rot, 4, 'Z') @ Matrix.Scale(s, 4); mov += 1
print(f"caixas já dentro do telhado: {ok_n}; movidas para dentro: {mov}; sem lugar válido (ficaram como estavam): {len(falha)} {falha[:10]} ({time.time()-T0:.0f}s)")
bpy.ops.wm.save_mainfile()
w = bpy.context.window_manager.windows[0]; a_ = [xx for xx in w.screen.areas if xx.type == 'VIEW_3D'][0]; r_ = [xx for xx in a_.regions if xx.type == 'WINDOW'][0]
sp = a_.spaces.active; rv = sp.region_3d
def foto(nome, loc, dist, dirv):
    rv.view_location = Vector(loc); rv.view_distance = dist; rv.view_rotation = Vector(dirv).normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=a_, region=r_): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(PASTA, nome))
cx = [o for o in bpy.data.objects if o.type == 'MESH' and o.data.name == "CaixaGLB"]; random.shuffle(cx)
for k, o in enumerate(cx[:4]):
    p = o.matrix_world.translation; foto(f"caixa2_{k}.png", (p.x, p.y, p.z), 14 + 4 * k, (0.6 - 0.2 * k, -0.7 + 0.15 * k, 0.5))
foto("caixa2_rua.png", (0, 45, 6), 60, (0.1, 0.9, 0.5))
foto("caixa2_geral.png", (0, -30, 10), 80, (0.4, 0.7, 0.75))
print("ok")
