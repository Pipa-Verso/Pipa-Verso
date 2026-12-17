import bpy
col = bpy.data.collections["VAR_Praca_Casa1_2"]
n = 0
for o in col.objects:
    if o.type != 'MESH': continue
    for s in o.material_slots:
        if s.material and s.material.name.startswith("Concrete"):
            n += 1
            if n < 4: print(o.name, s.link, s.material.name, tuple(round(v,2) for v in s.material.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value), tuple(round(v,2) for v in s.material.diffuse_color))
print("slots Concrete", n)
m = bpy.data.materials["Concrete"]; print("orig", [ (nd.type, nd.name) for nd in m.node_tree.nodes])
