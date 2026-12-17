FS=(10, 30, 74, 120, 140, 150, 158, 166, 172, 176)
PREF="151"
# Fotos da PRÓPRIA prévia (linha do tempo da tela), para conferir o que o Eduardo vê.
import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
sc = bpy.context.scene; P = globals().get("PREF", "141")
for f in globals().get("FS", (1, 20, 50, 73, 74, 100, 133, 140, 150, 160, 170, 176)):
    sc.frame_set(f); bpy.context.view_layer.update()
    for v, yaw, pit in (("a", -35, 10), ("b", 60, 10)):
        foto_lib.render(f"{P}_f{f:03d}_{v}", (0.25, -0.15, 0.6), 2.0, yaw, pit, res=(600, 600))
