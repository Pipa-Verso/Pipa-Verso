import bpy
ACAO = "varrer_ida"
def prep():
    A = bpy.data.actions; act = A.get(ACAO)
    arm = bpy.data.objects.get("Genies")
    log = []
    if arm and act:
        arm.animation_data_create(); arm.animation_data.action = act
        try:
            if act.slots: arm.animation_data.action_slot = act.slots[0]
        except Exception as e: log.append(str(e))
    for o in bpy.data.objects:
        n = o.name.lower()
        if "escada" in n or "ladder" in n or "degrau" in n or "corrimao" in n or "muro_ver" in n:
            o.hide_set(True)
    vo = bpy.data.objects.get("vassoura")
    if vo:
        vo.hide_set(False)
        log.append(f"vassoura acao={vo.animation_data.action.name if vo.animation_data and vo.animation_data.action else None} parent={vo.parent and vo.parent.name} cons={[c.type for c in vo.constraints]}")
    s = bpy.context.scene
    if act:
        a, b = act.frame_range; s.frame_start = int(a); s.frame_end = int(b); s.frame_set(int(a))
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
    open(r"D:\Pipa Verse\Pipa-Verse\tools\agentes_29-10\gari\ver\log2.txt","w",encoding="utf-8").write(f"{act and act.frame_range[:]} {log}\n")
bpy.app.timers.register(prep, first_interval=3.0)
