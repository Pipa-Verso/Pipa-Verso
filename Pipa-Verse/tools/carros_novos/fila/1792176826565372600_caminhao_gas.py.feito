# Caminhão do gás: tira a carga original da carroceria (tábuas, amarras, caixas, bagageiro em arco) e põe botijões P13
import bpy, bmesh, math
from mathutils import Vector, Matrix
raiz = bpy.data.objects["Veiculo_CaminhaoGas"]; inv = raiz.matrix_world.inverted()
o = next(c for c in raiz.children_recursive if "Flatbed_Trim" in c.name)
PISO_Z = 0.87
# ---- 1) apaga ilhas da carga
me = o.data
bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table()
M = inv @ o.matrix_world
vistos = set(); apagar = []
for v in bm.verts:
    if v.index in vistos: continue
    s, p = [], [v]; vistos.add(v.index)
    while p:
        a = p.pop(); s.append(a)
        for e in a.link_edges:
            b = e.other_vert(a)
            if b.index not in vistos: vistos.add(b.index); p.append(b)
    cs = [M @ a.co for a in s]
    mnx, mxx = min(c.x for c in cs), max(c.x for c in cs)
    mny, mxy = min(c.y for c in cs), max(c.y for c in cs)
    mnz, mxz = min(c.z for c in cs), max(c.z for c in cs)
    em_cima = mnz >= PISO_Z - 0.025 and mxy < -0.1                 # em cima do piso, atrás da grade da cabine
    guarda = mnx > 0.85 or mxx < -0.85                              # guardas laterais baixas ficam
    piso = (mxx - mnx) > 1.5 and mxz - mnz < 0.02                   # o próprio piso fica
    if em_cima and not guarda and not piso:
        apagar.extend(s)
n_ap = len(apagar)
bmesh.ops.delete(bm, geom=list(set(apagar)), context="VERTS")
bm.to_mesh(me); bm.free(); me.update()
print("vértices de carga apagados:", n_ap)

# ---- 2) botijão: junta as peças, escala para 47 cm de altura, reduz faces
bot_col = bpy.data.collections["Botijao"]
pecas = [b for b in bot_col.all_objects if b.type == "MESH"]
for b in pecas:
    mw = b.matrix_world.copy(); b.parent = None; b.matrix_world = mw
for b in [b for b in bot_col.all_objects if b.type != "MESH"]:
    bpy.data.objects.remove(b, do_unlink=True)
bpy.ops.object.select_all(action="DESELECT")
for b in pecas: b.select_set(True)
bpy.context.view_layer.objects.active = pecas[0]
bpy.ops.object.make_single_user(object=True, obdata=True)
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
bpy.ops.object.join()
bot = bpy.context.view_layer.objects.active; bot.name = "Botijao_P13"
vs = [bot.matrix_world @ v.co for v in bot.data.vertices]
mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs))); mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
alto = mx.z - mn.z
s = 0.47 / alto
c = Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))
bot.data.transform(Matrix.Scale(s, 4) @ Matrix.Translation(-c)); bot.matrix_world = Matrix.Identity(4)
f0 = len(bot.data.polygons)
if f0 > 700:
    d = bot.modifiers.new("dec", "DECIMATE"); d.ratio = 700 / f0
    bpy.ops.object.modifier_apply(modifier="dec")
vs = [v.co for v in bot.data.vertices]
diam = max(v.x for v in vs) - min(v.x for v in vs)
print(f"botijão: {f0} -> {len(bot.data.polygons)} faces, diâmetro {diam:.3f} m, altura 0,47 m")

# ---- 3) fileiras na carroceria (piso x[-0.98,0.98] y[-2.39,-0.10] no espaço da raiz)
passo = diam + 0.035
nx = int((1.80) // passo); ny = int((2.24) // passo)
x0 = -(nx - 1) * passo / 2; y0 = -0.10 - 0.06 - passo / 2
copias = []
for i in range(nx):
    for j in range(ny):
        b = bot.copy(); b.data = bot.data
        raiz.users_collection[0].objects.link(b)
        ang = math.radians((i * 37 + j * 53) % 360)                 # válvula virada para lados diferentes, como na vida real
        b.matrix_world = raiz.matrix_world @ Matrix.Translation(Vector((x0 + i * passo, y0 - j * passo, PISO_Z))) @ Matrix.Rotation(ang, 4, "Z")
        copias.append(b)
bpy.ops.object.select_all(action="DESELECT")
for b in copias: b.select_set(True)
bpy.context.view_layer.objects.active = copias[0]
bpy.ops.object.make_single_user(object=True, obdata=True)
bpy.ops.object.join()
carga = bpy.context.view_layer.objects.active; carga.name = "CaminhaoGas_Botijoes"
mw = carga.matrix_world.copy(); carga.parent = raiz; carga.matrix_world = mw
bot.hide_set(True); bot.hide_render = True
print(f"{nx} x {ny} = {nx*ny} botijões, {len(carga.data.polygons)} faces na carga")
bpy.ops.wm.save_mainfile()
