# Kia: versão de longe (LOD1) da carroceria = cópia com Decimate 25% (sufixo _LOD1), mesma hierarquia; o Unity troca pela
# distância (LODGroup). De perto fica a malha original (só com dissolução planar sem perda).
import bpy
def tri(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
col = bpy.data.collections["Kia"]
for o in [o for o in col.all_objects if o.name.endswith("_LOD1")]: bpy.data.objects.remove(o)
corpo = [o for o in col.all_objects if o.type == 'MESH' and "_Roda_" not in o.name and len(o.data.polygons) > 0]
t0 = t1 = 0
for o in corpo:
    c = o.copy(); c.data = o.data.copy(); c.name = o.name + "_LOD1"; col.objects.link(c); c.parent = o.parent; c.matrix_parent_inverse = o.matrix_parent_inverse.copy()
    t = tri(c); t0 += t
    if t > 600:
        md = c.modifiers.new("dec", 'DECIMATE'); md.decimate_type = 'COLLAPSE'; md.ratio = 0.25; md.use_collapse_triangulate = True
        with bpy.context.temp_override(object=c, active_object=c): bpy.ops.object.modifier_apply(modifier=md.name)
    t1 += tri(c)
print("Kia LOD0 carroceria", t0, "tri; LOD1", t1, "tri")
bpy.ops.wm.save_mainfile()
