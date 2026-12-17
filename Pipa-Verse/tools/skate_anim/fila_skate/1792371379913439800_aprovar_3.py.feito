# 18/10/2026 — Eduardo aprovou manual, nose manual e casper (v2/v4): cópia vm_<x>_APROVADA (+ _skate). As 29 estão aprovadas.
import bpy
for n in ("manual", "nose_manual", "casper"):
    for suf in ("", "_skate"):
        src = bpy.data.actions["vm_" + n + suf]; nm = "vm_" + n + "_APROVADA" + suf
        if bpy.data.actions.get(nm): bpy.data.actions.remove(bpy.data.actions[nm])
        c = src.copy(); c.name = nm; c.use_fake_user = True
print("aprovadas:", len([a for a in bpy.data.actions if a.name.startswith("vm_") and a.name.endswith("_APROVADA")]))
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)
