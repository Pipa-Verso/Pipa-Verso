import bpy
F = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Animacoes\Genies\genies_varrer_ida.fbx"
def prep():
    bpy.ops.object.select_all(action="SELECT"); bpy.ops.object.delete()
    bpy.ops.import_scene.fbx(filepath=F)
    arm = next((o for o in bpy.data.objects if o.type == "ARMATURE"), None)
    log = [o.name + ":" + o.type for o in bpy.data.objects]
    act = arm.animation_data.action if arm and arm.animation_data else None
    s = bpy.context.scene
    if act:
        a, b = act.frame_range; s.frame_start = int(a); s.frame_end = int(b); s.frame_set(int(a))
    for w in bpy.context.window_manager.windows:
        for ar in w.screen.areas:
            if ar.type == "VIEW_3D":
                ar.spaces[0].shading.type = "MATERIAL"
                with bpy.context.temp_override(window=w, area=ar, region=[r for r in ar.regions if r.type=="WINDOW"][0]):
                    bpy.ops.object.select_all(action="SELECT")
                    bpy.ops.view3d.view_selected()
                with bpy.context.temp_override(window=w, area=ar):
                    bpy.ops.screen.animation_play()
                break
    open(r"D:\Pipa Verse\Pipa-Verse\tools\agentes_29-10\gari\ver\log3.txt","w",encoding="utf-8").write(f"{act and act.name} {act and act.frame_range[:]} {log}\n")
bpy.app.timers.register(prep, first_interval=2.0)
