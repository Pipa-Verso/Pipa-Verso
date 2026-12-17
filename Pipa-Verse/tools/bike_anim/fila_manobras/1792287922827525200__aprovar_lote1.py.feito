import bpy, shutil
for t in list(getattr(bpy.app.timers, "__dict__", {})): pass
try:
    import sys
    m = sys.modules.get("__fila__")
except Exception: pass
ns = bpy.app.driver_namespace; ns["_man"] = []   # para o laço (o _passo some sem ações)
LOTE = ["manual", "nose_manual", "endo", "track_stand", "hop_180", "hop_360", "one_hander", "one_footer"]
feitas = []
for a in list(bpy.data.actions):
    for mm in LOTE:
        base = "bmx_" + mm
        if a.name == base or a.name == base + "_bike" or a.name.startswith(base + "_guidao_"):
            if a.name.endswith("_APROVADA"): continue
            a.name = a.name + "_APROVADA"; a.use_fake_user = True; feitas.append(a.name)
print(len(feitas), "renomeadas:", feitas)
bpy.ops.wm.save_mainfile()
shutil.copy2(bpy.data.filepath, bpy.data.filepath.replace("bike_genies.blend", "bike_genies_manobras_lote1_aprovado_2026-10-17.blend"))
print("salvo + backup")
