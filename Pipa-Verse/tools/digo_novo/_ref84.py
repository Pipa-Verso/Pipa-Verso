ACAO="digo_puxar_linha"
PREF="84"
QS=(1,5,9,17)
import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib); import ref_carretel; importlib.reload(ref_carretel)
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]
R.animation_data.action = bpy.data.actions[globals().get("ACAO", "digo_pipa_parado")]
P = globals().get("PREF", "82")
for q in globals().get("QS", (1,)):
    bpy.context.scene.frame_set(q); cen, lat = ref_carretel.atualizar(globals().get("SINAL", 1.0))
    for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (R.name, M.name, "ref_carretel", "ref_linha"))
    print(q, "eixo do carretel", tuple(round(c, 2) for c in lat))
    for v, yaw, pit in (("frente", 0, 8), ("diag", -40, 8), ("lado", -90, 5), ("perto", -25, 20)):
        perto = v == "perto"
        foto_lib.render(f"{P}_q{q:03d}_{v}", (cen.x, cen.y, cen.z + 0.05) if perto else (0, -0.1, 1.0), 0.75 if perto else 1.9, yaw, pit, res=(500, 600))
