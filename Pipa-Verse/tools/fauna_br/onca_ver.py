import bpy
col = bpy.data.collections["Onca"]
for o in col.all_objects:
    print(o.name, o.type, "pai", o.parent.name if o.parent else None, "loc", tuple(round(x,3) for x in o.matrix_world.translation), "esc", tuple(round(x,3) for x in o.matrix_world.to_scale()), "oculto", o.hide_get(),
          ("v %d mats %s mods %s" % (len(o.data.vertices), [m.name for m in o.data.materials], [m.type for m in o.modifiers])) if o.type == 'MESH' else "")
arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]; g = [o for o in col.all_objects if o.type == 'MESH' and len(o.data.vertices) > 5000][0]
dg = bpy.context.evaluated_depsgraph_get(); bpy.context.scene.frame_set(0); me = g.evaluated_get(dg).to_mesh(); ws = [g.matrix_world @ v.co for v in me.vertices]
for i, n in enumerate("xyz"): print(n, round(min(w[i] for w in ws), 3), round(max(w[i] for w in ws), 3))
g.evaluated_get(dg).to_mesh_clear()
pb = {b.name: arm.matrix_world @ b.head_local for b in arm.data.bones}
for n in ("PantherPelvis_42", "head_27", "PantherTail5_37", "PantherLLegPalm_3", "PantherLLegPalm (1)_13"): print(n, tuple(round(x, 3) for x in pb[n]))
print("vertex groups", len(g.vertex_groups))
