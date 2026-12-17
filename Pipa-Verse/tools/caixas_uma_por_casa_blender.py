# Uma caixa d'água por prédio, tamanho proporcional à altura (Eduardo, 02/10): apaga todas as caixas (CaixaGLB) de cada casa
# e põe UMA no telhado do bloco mais alto, deslocada do centro para não ficar na borda. Diâmetro = 0,9 + 0,1*altura (1,0–2,2 m).
# Roda via tools/bl.sh.
import bpy, json, math, os, random, collections
import numpy as np
from mathutils import Vector, Matrix

random.seed(12)
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; T = os.path.join(RAIZ, "tools"); PASTA = os.path.join(T, "fila_blender")
B = {b["n"]: b for b in json.load(open(os.path.join(T, "blocos_colisao.json"), encoding="utf-8-sig"))}
me_c = bpy.data.meshes["CaixaGLB"]
co = np.empty(len(me_c.vertices) * 3, np.float32); me_c.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
DIAM = max(co[:, 0].max() - co[:, 0].min(), co[:, 1].max() - co[:, 1].min())
# caixas fora de casa (em Rua/Objeto) tambem saem: so predios tem caixa
for o in [o for o in bpy.data.objects if o.type == 'MESH' and o.data.name == "CaixaGLB"]:
    bpy.data.objects.remove(o)
n = 0; tam = collections.Counter()
for col in bpy.data.collections["Casas"].children:
    e = next((o for o in col.objects if o.type == 'EMPTY'), None)
    if not e or not e.get("blocos"): continue
    bl = [B[b] for b in e["blocos"].split(",") if b in B]
    if not bl or max(max(b["sx"], b["sz"]) for b in bl) < 2.5: continue
    piso = min(b["y"] - b["sy"] / 2 for b in bl)
    if max(b["y"] + b["sy"] / 2 for b in bl) - piso < 2.2: continue      # degraus/muretas nao sao predios
    # bloco mais alto (topo), excluindo cubinhos (<= 3,5 m) — a caixa fica no telhado grande mais alto
    grandes = [b for b in bl if max(b["sx"], b["sz"]) > 3.5] or bl
    top = max(grandes, key=lambda b: b["y"] + b["sy"] / 2); topo = top["y"] + top["sy"] / 2
    H = topo - piso
    d = max(1.0, min(2.2, 0.9 + 0.1 * H))
    # posicao: dentro do telhado, afastada da borda (margem = raio + 0,4), deslocamento aleatorio
    a = math.radians(top["yaw"]); mx = max(0.0, top["sx"] / 2 - d / 2 - 0.4); mz = max(0.0, top["sz"] / 2 - d / 2 - 0.4)
    lx = random.uniform(-mx, mx) * 0.7; lz = random.uniform(-mz, mz) * 0.7
    x = top["x"] + lx * math.cos(a) + lz * math.sin(a); y = top["z"] - lx * math.sin(a) + lz * math.cos(a)
    ob = bpy.data.objects.new(col.name + "_CaixaDagua", me_c); col.objects.link(ob); ob.parent = e
    ob.matrix_world = Matrix.Translation((x, y, topo)) @ Matrix.Rotation(random.uniform(0, 2 * math.pi), 4, 'Z') @ Matrix.Scale(d / DIAM, 4)
    n += 1; tam[round(d, 1)] += 1
print("caixas: uma por predio:", n, "| diametros:", sorted(tam.items()))
bpy.ops.wm.save_mainfile()
w = bpy.context.window_manager.windows[0]; a_ = [xx for xx in w.screen.areas if xx.type == 'VIEW_3D'][0]; r_ = [xx for xx in a_.regions if xx.type == 'WINDOW'][0]
sp = a_.spaces.active; rv = sp.region_3d
def foto(nome, loc, dist, dirv):
    rv.view_location = Vector(loc); rv.view_distance = dist; rv.view_rotation = Vector(dirv).normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=a_, region=r_): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(PASTA, nome))
cx = [o for o in bpy.data.objects if o.type == 'MESH' and o.data.name == "CaixaGLB"]; random.shuffle(cx)
for k, o in enumerate(cx[:4]):
    p = o.matrix_world.translation; foto(f"caixa1_{k}.png", (p.x, p.y, p.z), 14 + 4 * k, (0.6 - 0.2 * k, -0.7 + 0.15 * k, 0.5))
foto("caixa1_geral.png", (0, -30, 10), 80, (0.4, 0.7, 0.75))
foto("caixa1_geral2.png", (-50, -60, 10), 80, (0.3, -0.8, 0.7))
print("ok")
