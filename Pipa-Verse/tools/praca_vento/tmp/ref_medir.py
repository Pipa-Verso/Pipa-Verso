import bpy, re, collections
from mathutils import Vector
REF = r"D:\Pipa Verse\Pipa-Verse\cenarios\novo_mapa\02_correcoes_0310.blend"
with bpy.data.libraries.load(REF, link=False) as (de, para):
    todos = list(de.objects)
quero = [n for n in todos if re.match(r"(Degrau_C\d+$|EscadaLaje\w*$|Escada\w*$|Corrimao\w*$|Poste_\d\d$|calcada_obj\w*$|asfalto_obj\w*$|Casa_G(4|21|5)_Porta\w*$|Casa_G(4|21)_Janela\w*$|piso\w*$)", n)]
with bpy.data.libraries.load(REF, link=False) as (de, para):
    para.objects = quero
col = bpy.data.collections.new("_REF_TEMP"); bpy.context.scene.collection.children.link(col)
objs = [o for o in para.objects if o is not None]
for o in objs: col.objects.link(o)
bpy.context.view_layer.update()
def bb(o):
    pts = [o.matrix_world @ Vector(c) for c in o.bound_box]
    return Vector([min(p[i] for p in pts) for i in range(3)]), Vector([max(p[i] for p in pts) for i in range(3)])
def zs(o):
    return sorted(set(round((o.matrix_world @ v.co).z, 2) for v in o.data.vertices))
res = collections.defaultdict(list)
for o in objs:
    if o.type != 'MESH': continue
    mn, mx = bb(o); d = mx - mn
    k = re.sub(r"[\d.]+$", "", o.name)
    res[k].append((o.name, [round(v, 2) for v in d], round(mn.z, 2)))
for k, v in res.items():
    print(k, len(v)); 
    for e in v[:6]: print("   ", e)
# degraus: alturas distintas
for o in objs:
    if o.name.startswith("Degrau_C") and o.type == 'MESH':
        z = zs(o); print("DEGRAU", o.name, "níveis z:", z[:12], "n verts", len(o.data.vertices)); 
        if len(res["Degrau_C"]) > 0: break
# escadas de laje: níveis
for o in objs:
    if o.name.startswith("EscadaLaje") and o.type == 'MESH':
        z = zs(o); print("ESCADALAJE", o.name, "níveis z:", z[:20]); break
for o in objs:
    if o.name.startswith("Escada") and not o.name.startswith("EscadaLaje") and o.type == 'MESH':
        z = zs(o); print("ESCADA", o.name, "níveis z:", z[:20], "dims", [round(v,2) for v in o.dimensions]); break
for o in objs:
    if o.name.startswith("Corrimao") and o.type == 'MESH':
        print("CORRIMAO", o.name, [round(v,2) for v in o.dimensions], bb(o)[0].z, bb(o)[1].z); break
# poste
for o in objs:
    if re.match(r"Poste_\d\d$", o.name): mn, mx = bb(o); print("POSTE", o.name, "altura", round(mx.z - mn.z, 2), "props", {k: o[k] for k in o.keys() if not k.startswith("_")}); break
# calçada x asfalto
for k in ("calcada_obj", "asfalto_obj", "piso"):
    for e in res.get(k, [])[:3]: print(k, e)
for o in objs:
    if o.name.startswith("calcada_obj") and o.type == 'MESH': print("CALCADA niveis", o.name, zs(o)[:6]); break
for o in objs:
    if o.name.startswith("asfalto_obj") and o.type == 'MESH': print("ASFALTO niveis", o.name, zs(o)[:6]); break
# limpa
for o in objs: bpy.data.objects.remove(o)
bpy.data.collections.remove(col)
for me in list(bpy.data.meshes):
    if me.users == 0: bpy.data.meshes.remove(me)
for m in list(bpy.data.materials):
    if m.users == 0: bpy.data.materials.remove(m)
print("limpo; objetos na cena:", len(bpy.data.objects))

# ---- assets reaproveitáveis ----
with bpy.data.libraries.load(REF, link=False) as (de, para):
    todos = list(de.objects); malhas = list(de.meshes)
print("MESHES arvore/rua:", sorted(set(re.sub(r"[.\d]+$", "", m) for m in malhas if re.search(r"(?i)tree|bush|palm|folha|arv|poste|street|banco|lixeira|bench|trash|grade|cerca|fence|vaso|fejka|monstera|yucca|dypsis|strelitzia", m)))[:80])
print("OBJETOS Objeto_*:", sorted(set(re.sub(r"^Objeto_\d+_?", "", n) for n in todos if n.startswith("Objeto_")))[:80])
print("OBJETOS Rectangle/giro/palmeira/arvore:", [n for n in todos if re.match(r"(?i)(Rectangle|giro|palmeira|arvore|Vaso_)", n)][:30])
rep = {}
for n in todos:
    k = re.sub(r"[.\d]+$", "", n)
    if k in ("Tree_01_A_LOD", "Tree_02_B_LOD", "Tree_Willow_B_LOD", "Bush_01_LOD", "SM_FoliageBush", "Bush", "palmeira", "arvore_arvore_media", "arvore_palmeira", "Poste_") and k not in rep: rep[k] = n
print("rep", rep)
with bpy.data.libraries.load(REF, link=False) as (de, para):
    para.objects = list(rep.values())
col = bpy.data.collections.new("_REF_TEMP2"); bpy.context.scene.collection.children.link(col)
objs = [o for o in para.objects if o]
for o in objs: col.objects.link(o)
bpy.context.view_layer.update()
for o in objs:
    mn, mx = bb(o)
    print("ASSET", o.name, o.type, "dims", [round(v, 2) for v in (mx - mn)], "base z", round(mn.z, 2), "verts", len(o.data.vertices) if o.type == 'MESH' else '-', "mats", [m.name for m in o.data.materials if m][:3] if o.type == 'MESH' else '-', "pai", o.parent.name if o.parent else None, "scale", [round(v,3) for v in o.scale])
for o in objs: bpy.data.objects.remove(o)
bpy.data.collections.remove(col)
for me in list(bpy.data.meshes):
    if me.users == 0: bpy.data.meshes.remove(me)
print("limpo2; objetos na cena:", len(bpy.data.objects))
