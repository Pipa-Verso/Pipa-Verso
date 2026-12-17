import bpy, shutil
ns = bpy.app.driver_namespace; ns["_man"] = []
LOTE = ["wheelie_andando", "fakie", "half_cab", "no_footer", "tabletop"]
feitas = []
for a in list(bpy.data.actions):
    for mm in LOTE:
        base = "bmx_" + mm
        if (a.name == base or a.name == base + "_bike" or a.name.startswith(base + "_peca_")) and not a.name.endswith("_APROVADA"):
            a.name = a.name + "_APROVADA"; a.use_fake_user = True; feitas.append(a.name)
print(len(feitas), "renomeadas:", feitas)
bpy.ops.wm.save_mainfile()
shutil.copy2(bpy.data.filepath, bpy.data.filepath.replace("bike_genies.blend", "bike_genies_manobras_lote2_aprovado_2026-10-18.blend"))
print("salvo + backup")
