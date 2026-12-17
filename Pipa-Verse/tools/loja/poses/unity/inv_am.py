import bpy
print(bpy.data.filepath)
G = bpy.data.objects["Genies"]; print("acao", G.animation_data.action.name if G.animation_data.action else None, [ (a.name, tuple(a.frame_range)) for a in bpy.data.actions if 'amarra' in a.name])
for o in bpy.data.objects:
    if o.name.startswith("amarracao"): print(o.name, o.type, o.parent.name if o.parent else "", o.parent_type, o.parent_bone, o.animation_data.action.name if o.animation_data and o.animation_data.action else "", [m.type for m in o.modifiers], [c.type+":"+(c.subtarget or "") for c in o.constraints], o.data.shape_keys is not None if o.type=='MESH' else "", len(o.data.vertices) if o.type=='MESH' else "")
sc = bpy.context.scene
import mathutils
def snap():
    dg = bpy.context.evaluated_depsgraph_get(); r = {}
    for o in bpy.data.objects:
        if o.name.startswith("amarracao") and o.type == 'MESH':
            me = o.evaluated_get(dg).to_mesh(); r[o.name] = [o.matrix_world @ v.co for v in me.vertices]; o.evaluated_get(dg).to_mesh_clear()
    return r
sc.frame_set(0); a = snap(); sc.frame_set(30); b = snap(); sc.frame_set(0)
for k in a: print(k, "desloc. máx q0×q30 (mm)", round(max((p - q).length for p, q in zip(a[k], b[k])) * 1000, 2))
