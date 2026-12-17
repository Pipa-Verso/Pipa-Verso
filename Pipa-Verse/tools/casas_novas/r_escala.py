# Aplica a escala real de cada modelo (medida por porta/pé-direito) e põe um boneco de 1,75 m
# na frente de cada um para conferir nas fotos. Fonte da verdade: ESCALA (gravada em escala.json).
import bpy, json, os
from mathutils import Vector

RAIZ = r"D:\Pipa Verse\Pipa-Verse\tools\casas_novas"
ESCALA = globals().get("ESCALA") or json.load(open(os.path.join(RAIZ, "escala.json"), encoding="utf-8"))
json.dump(ESCALA, open(os.path.join(RAIZ, "escala.json"), "w", encoding="utf-8"), indent=1)

mat = bpy.data.materials.get("REF_pessoa") or bpy.data.materials.new("REF_pessoa")
mat.diffuse_color = (1, 0.1, 0.6, 1)
x = 0.0
for ident in ["Praca_Casa1", "Praca_Casa2", "Vila_Casa1", "Vila_Casa2", "Vila_Casa3", "Galpao", "Loterica", "Mecanica", "Predio1"]:
    raiz = bpy.data.objects["CASA_" + ident]
    raiz.scale = (ESCALA[ident],) * 3
    bpy.context.view_layer.update()
    ps = [o.matrix_world @ Vector(c) for o in raiz.children_recursive if o.type == 'MESH' for c in o.bound_box]
    lo = Vector((min(p.x for p in ps), min(p.y for p in ps), min(p.z for p in ps)))
    hi = Vector((max(p.x for p in ps), max(p.y for p in ps), max(p.z for p in ps)))
    raiz.location.x += x - lo.x
    x += (hi.x - lo.x) + 6
    bpy.context.view_layer.update()
    nome = "REF_" + ident
    ref = bpy.data.objects.get(nome)
    if not ref:
        me = bpy.data.meshes.new(nome)
        import bmesh
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0); bm.to_mesh(me); bm.free()
        me.materials.append(mat)
        ref = bpy.data.objects.new(nome, me)
        bpy.data.collections["MOD_" + ident].objects.link(ref)
    ref.scale = (0.5, 0.3, 1.75)
    ref.location = (lo.x - 0.6, lo.y - 0.5, 0.875)
    print(ident, "escala", ESCALA[ident], "tam", [round(v, 2) for v in (hi - lo)])
