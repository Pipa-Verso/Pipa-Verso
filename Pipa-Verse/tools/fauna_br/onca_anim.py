import bpy
arm = [o for o in bpy.data.collections["Onca"].all_objects if o.type == 'ARMATURE'][0]; sc = bpy.context.scene
ac = arm.animation_data.action if arm.animation_data else None
print("armadura", arm.name, "ação", ac.name if ac else None, "quadros", tuple(ac.frame_range) if ac else None, "fps", sc.render.fps)
for c in bpy.data.collections: c.hide_viewport = (c.name != "Onca")
pe = arm.pose.bones.get("PantherLLegPalm_3") or [b for b in arm.pose.bones if "Palm" in b.name][0]; pel = [b for b in arm.pose.bones if "Pelvis" in b.name][0]; cab = [b for b in arm.pose.bones if b.name.startswith("head")][0]
for f in range(int(ac.frame_range[0]), int(ac.frame_range[1]) + 1, 12):
    sc.frame_set(f); bpy.context.view_layer.update(); M = arm.matrix_world
    print(f"q{f:3d} pelve {tuple(round(x,3) for x in M @ pel.head)} pata {tuple(round(x,3) for x in M @ pe.head)} cabeça z {round((M @ cab.head).z,3)}")
OVERLAYS = False; SHADING = 'MATERIAL'
vis = [o.name for o in bpy.data.collections["Onca"].all_objects if o.type == 'MESH' and not o.hide_get()]
for f in (0, 30, 60, 90, 120, 180):
    sc.frame_set(f); bpy.context.view_layer.update()
    COL = "Onca"; VISTA = "lado"; NOME = f"onca_q{f:03d}"; OBJS = vis
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\foto.py", encoding="utf-8").read())
for c in bpy.data.collections: c.hide_viewport = False
