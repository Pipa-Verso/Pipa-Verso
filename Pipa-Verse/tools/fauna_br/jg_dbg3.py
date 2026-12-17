import bpy
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
g = [o for o in col.all_objects if o.type == 'MESH' and len(o.data.vertices) == 12656][0]
print("modificadores", [(m.type, m.name, getattr(m, "object", None) and m.object.name) for m in g.modifiers], "| pai", g.parent.name if g.parent else None, g.parent_type, g.parent_bone)
def malha(ac, f):
    arm.animation_data.action = bpy.data.actions[ac]; sc.frame_set(f); bpy.context.view_layer.update()
    me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); r = [g.matrix_world @ v.co for v in me.vertices]; g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear(); return r
a = malha("jg_parado_a_APROVADA", 0); b = malha("jg_andar", 5)
low = sorted(range(len(a)), key=lambda i: a[i].z)[:5]
for i in low:
    ws = sorted(((g.vertex_groups[x.group].name, round(x.weight, 2)) for x in g.data.vertices[i].groups), key=lambda t: -t[1])[:4]
    print(i, "neutro z %.3f andar z %.3f" % (a[i].z, b[i].z), ws)
