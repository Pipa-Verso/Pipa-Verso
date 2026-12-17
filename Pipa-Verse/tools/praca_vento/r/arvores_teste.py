import sys, importlib, bpy, bmesh
from mathutils import Vector, Matrix
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\praca_vento")
import praca_lib as L; importlib.reload(L)
lib = bpy.data.collections["Biblioteca_assets"]
grupos = {"LIB_Arvore_media": ["Object_0", "Object_1"], "LIB_Arvore_media2": ["Object_4.004", "Object_6.002"],
          "LIB_Arvore_grande": ["Folhas01_Folhas01_0", "Tronco_Tronco_0"]}
with bpy.data.libraries.load(L.REF, link=False) as (src, dst):
    dst.objects = [n for g in grupos.values() for n in g if n in src.objects]
bpy.context.view_layer.update()
for novo, nomes in grupos.items():
    if bpy.data.objects.get(novo): continue
    bm = bmesh.new(); mats = []
    for n in nomes:
        o = bpy.data.objects.get(n)
        if o is None: print("falta", n); continue
        me = o.data.copy(); me.transform(o.matrix_world)
        off = len(mats)
        for m in me.materials: mats.append(m)
        for p in me.polygons: p.material_index += off
        bm.from_mesh(me); bpy.data.meshes.remove(me)
    me = bpy.data.meshes.new(novo); bm.to_mesh(me); bm.free()
    for m in mats: me.materials.append(m)
    vs = [v.co for v in me.vertices]
    mn = Vector([min(v[i] for v in vs) for i in range(3)]); mx = Vector([max(v[i] for v in vs) for i in range(3)])
    me.transform(Matrix.Translation(-Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))))
    ob = bpy.data.objects.new(novo, me); lib.objects.link(ob)
    L.LIB_H[novo] = mx.z - mn.z
    print(novo, "dim", tuple(round(mx[i] - mn[i], 2) for i in range(3)), "faces", len(me.polygons), [m.name for m in mats])
for o in list(bpy.data.objects):
    if not o.users_collection: bpy.data.objects.remove(o)
# fila de teste longe da praça (x = 400)
col = L.colecao("_Teste_arvores")
for o in list(col.objects): bpy.data.objects.remove(o)
for i, n in enumerate(["LIB_Arvore_A", "LIB_Arvore_B", "LIB_Arvore_Willow", "LIB_Arvore_media", "LIB_Arvore_media2", "LIB_Arvore_grande", "LIB_Palmeira3D_1"]):
    src = bpy.data.objects[n]; ob = bpy.data.objects.new("T_" + n, src.data); col.objects.link(ob)
    h = src.dimensions.z; ob.scale = (9.0 / h,) * 3; ob.location = (400 + i * 12, 0, 0)
bpy.context.view_layer.update()
sc = bpy.context.scene; sc.render.resolution_x = 1600; sc.render.resolution_y = 600
print(L.foto("7_teste_arvores", (436, -45, 8), (436, 0, 4.5), lente=35))
