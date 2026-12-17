import bpy
for o in bpy.data.collections["Galinha_rig_ref"].all_objects:
    if o.type == 'MESH': print(o.name, o.hide_get(), o.parent.name if o.parent else None, [round(x,2) for x in o.matrix_world.to_scale()])
bpy.data.objects["Icosphere"].hide_set(True)
sc = bpy.context.scene
arm = bpy.data.objects["Object_5.001"]; rig = bpy.data.objects["chicken-rig"]
ac = bpy.data.actions["chicken-rig|walking"]
for ob in (arm, rig):
    if ob.animation_data is None: ob.animation_data_create()
    ob.animation_data.action = ac
    slot = [s for s in ac.slots if s.name_display == ob.name]
    if slot: ob.animation_data.action_slot = slot[0]
    print(ob.name, "slot", ob.animation_data.action_slot.name_display if ob.animation_data.action_slot else None)
for q in (0, 5, 10, 15):
    sc.frame_set(q)
    COL="Galinha_rig_ref"; VISTA="lado"; NOME=f"ref_andar_{q:02d}"
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\galinha\foto.py", encoding="utf-8").read())
