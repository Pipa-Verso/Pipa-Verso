import bpy, shutil
G = bpy.data.objects["Genies"]; R = bpy.data.objects["BMX_Azul"]
ag = bpy.data.actions["montar_bmx"]; ab = bpy.data.actions["montar_bmx_bike"]
for n in ("montar_bmx_APROVADA", "montar_bmx_bike_APROVADA"):
    o = bpy.data.actions.get(n)
    if o and o not in (ag, ab): bpy.data.actions.remove(o)
ag.name = "montar_bmx_APROVADA"; ab.name = "montar_bmx_bike_APROVADA"
ag.use_fake_user = True; ab.use_fake_user = True
assert G.animation_data.action.name == "montar_bmx_APROVADA", G.animation_data.action.name
assert R.animation_data.action.name == "montar_bmx_bike_APROVADA", R.animation_data.action.name
bpy.ops.wm.save_mainfile()
shutil.copy(bpy.data.filepath, bpy.data.filepath.replace(".blend", "_montar_bmx_aprovada_2026-10-06.blend"))
print("travado", ag.name, ab.name, int(ag.frame_range[1]))
