import sys, importlib, bpy
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\praca_vento")
import praca_lib; importlib.reload(praca_lib)
sc = bpy.context.scene; sc.render.resolution_x = 1200; sc.render.resolution_y = 800
print(praca_lib.foto("5_perto_sul", (-30, -95, 9), (-30, -55, 2), lente=24))
print(praca_lib.foto("6_perto_skate", (-80, 20, 22), (-108, 58, 0), lente=24))
for n in ("Arvore_001", "Arvore_010", "Palmeira_001"):
    o = bpy.data.objects.get(n)
    if o: print(n, o.data.name, tuple(round(v, 2) for v in o.location), tuple(round(v, 2) for v in o.scale), tuple(round(v, 2) for v in o.dimensions))
for n in ("LIB_Arvore_B", "LIB_Arvore_A"):
    o = bpy.data.objects[n]; print(n, [ (s.material.name, s.material.blend_method if s.material else None) for s in o.material_slots])
    for s in o.material_slots:
        m = s.material
        if m and m.use_nodes:
            print("   ", m.name, [ (nd.type, nd.image.name if getattr(nd,'image',None) else '') for nd in m.node_tree.nodes if nd.type in ('TEX_IMAGE','BSDF_PRINCIPLED')], tuple(round(c,2) for c in m.diffuse_color))
