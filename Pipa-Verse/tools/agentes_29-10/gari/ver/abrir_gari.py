import bpy
def prep():
    A = bpy.data.actions
    gari = A.get("gari"); vas = A.get("gari_vassoura")
    arm = None
    for o in bpy.data.objects:
        if o.type == "ARMATURE" and o.animation_data and o.animation_data.action and o.name.lower().startswith("genies"):
            arm = o
    if arm is None:
        arm = next((o for o in bpy.data.objects if o.type == "ARMATURE" and o.visible_get()), None)
    log = []
    if arm and gari:
        arm.animation_data_create(); arm.animation_data.action = gari
        try:
            if gari.slots: arm.animation_data.action_slot = gari.slots[0]
        except Exception as e: log.append(str(e))
    vo = None
    for o in bpy.data.objects:
        if "vassoura" in o.name.lower() and o.type == "MESH":
            vo = o
    if vo and vas:
        vo.animation_data_create(); vo.animation_data.action = vas
        try:
            if vas.slots: vo.animation_data.action_slot = vas.slots[0]
        except Exception as e: log.append(str(e))
        vo.hide_set(False); vo.hide_viewport = False
    s = bpy.context.scene
    if gari:
        a, b = gari.frame_range; s.frame_start = int(a); s.frame_end = int(b); s.frame_set(int(a))
    for w in bpy.context.window_manager.windows:
        for ar in w.screen.areas:
            if ar.type == "VIEW_3D":
                ar.spaces[0].shading.type = "MATERIAL"
                with bpy.context.temp_override(window=w, area=ar, region=[r for r in ar.regions if r.type=="WINDOW"][0]):
                    bpy.ops.object.select_all(action="DESELECT")
                    if arm: arm.select_set(True); bpy.context.view_layer.objects.active = arm
                    bpy.ops.view3d.view_selected()
                with bpy.context.temp_override(window=w, area=ar):
                    if not bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_play()
                break
    open(r"D:\Pipa Verse\Pipa-Verse\tools\agentes_29-10\gari\ver\log.txt","w",encoding="utf-8").write(
        f"arm={arm and arm.name} gari={gari and gari.frame_range[:]} vas_obj={vo and vo.name} vas={vas is not None} {log}\n")
    return None
bpy.app.timers.register(prep, first_interval=3.0)
