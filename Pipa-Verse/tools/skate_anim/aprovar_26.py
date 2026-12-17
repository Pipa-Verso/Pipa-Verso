# 18/10/2026 — Eduardo aprovou 26 manobras (todas menos manual, nose manual e casper): cópia vm_<x>_APROVADA (+ _skate).
import bpy
APROV = ["kickflip", "heelflip", "pop_shove_it", "shove_360", "varial_kickflip", "varial_heelflip", "hardflip", "inward_heelflip", "tre_flip",
         "laser_flip", "double_kickflip", "impossible", "nollie", "fs_180", "bs_180", "bigspin", "grind_50_50", "grind_5_0", "nosegrind",
         "smith", "feeble", "crooked", "boardslide", "lipslide", "tailslide", "darkslide"]
for n in APROV:
    for suf in ("", "_skate"):
        src = bpy.data.actions["vm_" + n + suf]; nm = "vm_" + n + "_APROVADA" + suf
        if bpy.data.actions.get(nm): bpy.data.actions.remove(bpy.data.actions[nm])
        c = src.copy(); c.name = nm; c.use_fake_user = True
print("aprovadas", len(APROV))
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)
