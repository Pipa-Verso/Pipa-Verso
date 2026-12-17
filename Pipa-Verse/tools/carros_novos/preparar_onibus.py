# Ônibus genérico (own.guest) no padrão do jogo: Veiculo_Onibus, frente +Y, 11,8 m, rodas Onibus_Roda_DE/DD/TE/TD
import bpy, bmesh, json, os, math
from mathutils import Vector, Matrix
D = r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos"
col = bpy.data.collections["Onibus_town"]
nome = "Onibus"
assert not bpy.data.objects.get("Veiculo_" + nome), "já preparado"
malhas = [o for o in col.all_objects if o.type == "MESH"]
for o in malhas:
    mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
for o in [o for o in col.all_objects if o.type != "MESH"]:
    bpy.data.objects.remove(o, do_unlink=True)
txt = bpy.data.objects.get("Object_2")              # adesivo "TOWN BUS" (inglês) sai
if txt: malhas.remove(txt); bpy.data.objects.remove(txt, do_unlink=True)
bpy.context.view_layer.update()
pts = [o.matrix_world @ v.co for o in malhas for v in o.data.vertices]
mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))); mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
c = (mn + mx) / 2
S = 11.8 / (mx.x - mn.x)
R = Matrix.Rotation(math.pi / 2, 4, "Z") @ Matrix.Scale(S, 4) @ Matrix.Translation(Vector((-c.x, -c.y, -mn.z)))   # frente +X -> +Y
for o in malhas: o.matrix_world = R @ o.matrix_world
bpy.ops.object.select_all(action="DESELECT")
for o in malhas: o.select_set(True)
bpy.context.view_layer.objects.active = malhas[0]
bpy.ops.object.make_single_user(object=True, obdata=True)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
bpy.ops.object.select_all(action="DESELECT")
raiz = bpy.data.objects.new("Veiculo_" + nome, None); col.objects.link(raiz); raiz.empty_display_type = "ARROWS"

def junta(objs, novo):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join(); j = bpy.context.view_layer.objects.active; j.name = novo; return j
def dizima(o, alvo):
    f = len(o.data.polygons)
    if f > alvo:
        m = o.modifiers.new("d", "DECIMATE"); m.ratio = alvo / f
        bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="d")
def centro(o):
    vs = [o.matrix_world @ v.co for v in o.data.vertices]
    a = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs))); b = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    return (a + b) / 2, b - a

frente = [bpy.data.objects[n] for n in ("Object_10.013", "Object_11")]
tras = [bpy.data.objects[n] for n in ("Object_12", "Object_13.013", "Object_14", "Object_15")]
# traseira: junta e separa por lado (eixo no meio vai com a direita)
t = junta(tras, "tmp_tras")
bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.mesh.separate(type="LOOSE"); bpy.ops.object.mode_set(mode="OBJECT")
partes = [o for o in bpy.context.selected_objects]
esq = [o for o in partes if centro(o)[0].x < -0.3]; dir_ = [o for o in partes if o not in esq]
info = {}
rodas = {}
for k, objs in (("DE", [o for o in frente if centro(o)[0].x < 0]), ("DD", [o for o in frente if centro(o)[0].x > 0]), ("TE", esq), ("TD", dir_)):
    r = junta(objs, f"{nome}_Roda_{k}") if len(objs) > 1 else objs[0]
    r.name = f"{nome}_Roda_{k}"
    dizima(r, 1400)
    # centro da roda = da parte do lado (sem o eixo do meio)
    vs = [r.matrix_world @ v.co for v in r.data.vertices if abs((r.matrix_world @ v.co).x) > 0.5]
    a = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs))); b = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    cen = (a + b) / 2; raio = (b.z - a.z) / 2
    r.data.transform(Matrix.Translation(-cen)); r.matrix_world = Matrix.Translation(cen)
    info["Roda_" + k] = {"raio": round(raio, 4), "centro": [round(v, 4) for v in cen]}
    if k[0] == "D":
        pv = bpy.data.objects.new(f"{nome}_Pivo_{k}", None); col.objects.link(pv); pv.location = cen; pv.parent = raiz
        r.parent = pv; r.matrix_parent_inverse = Matrix.Identity(4); r.location = (0, 0, 0)
    else:
        r.parent = raiz
    rodas[k] = r
for o in col.all_objects:
    if o.parent is None and o != raiz: o.parent = raiz
# emblema da pipa no centro da frente, na altura de 1,0 m
bpy.context.view_layer.update()
dg = bpy.context.evaluated_depsgraph_get()
ok, loc, nor, *_ = bpy.context.scene.ray_cast(dg, Vector((0, 20, 1.0)), Vector((0, -1, 0)))
if ok:
    EMB = bpy.data.objects["Emblema_Pipa"]
    e = EMB.copy(); e.data = EMB.data; col.objects.link(e); e.name = f"{nome}_Emblema_frente"; e.hide_set(False)
    s = 0.14 / 0.1248
    e.matrix_world = Matrix.Translation(loc + Vector((0, 0.004, 0))) @ Matrix.Rotation(math.pi, 4, "Z") @ Matrix.Scale(s, 4) @ Matrix.Translation(Vector((0, 0, -0.1248 * 0.45)))
    e.parent = raiz; e.matrix_parent_inverse = Matrix.Identity(4)
    e.matrix_world = Matrix.Translation(loc + Vector((0, 0.004, 0))) @ Matrix.Rotation(math.pi, 4, "Z") @ Matrix.Scale(s, 4) @ Matrix.Translation(Vector((0, 0, -0.1248 * 0.45)))
# fila: depois dos carros
xs = [o.matrix_world.translation.x for o in bpy.data.objects if o.name.startswith("Veiculo_") and o != raiz]
raiz.location.x = max(xs) + 6 if xs else 0
rj = json.load(open(os.path.join(D, "rodas_novos.json"))); rj[nome] = info
json.dump(rj, open(os.path.join(D, "rodas_novos.json"), "w"), indent=1)
pts = [o.matrix_world @ Vector(cc) for o in raiz.children_recursive if o.type == "MESH" for cc in o.bound_box]
print("ônibus:", [round(max(p[i] for p in pts) - min(p[i] for p in pts), 2) for i in range(3)], info, "faces", sum(len(o.data.polygons) for o in raiz.children_recursive if o.type == "MESH"))
bpy.ops.wm.save_mainfile()
