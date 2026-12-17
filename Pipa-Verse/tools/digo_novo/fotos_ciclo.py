import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
ACAO = globals().get("ACAO", "andar"); PREF = globals().get("PREF", "11")
N = bpy.data.objects["Digo_novo_genies"]; C = bpy.data.objects["Digo_novo_corpo"]; N.animation_data_create()
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (N.name, C.name))
a = bpy.data.actions[ACAO]; N.animation_data.action = a
if N.animation_data.action_slot is None and len(a.slots): N.animation_data.action_slot = a.slots[0]
f0, f1 = int(a.frame_range[0]), int(a.frame_range[1])
for q in range(f0, f1, 2):
    bpy.context.scene.frame_set(q); P = lambda b: N.matrix_world @ N.pose.bones[b].head; h = P("Hips")
    foto_lib.render(f"{PREF}_{ACAO}_q{q:02d}_frente", (h.x, h.y, 0.82), 1.7, 0, 3, res=(600, 900))
    foto_lib.render(f"{PREF}_{ACAO}_q{q:02d}_gola", P("Neck"), 0.45, 0, 10, res=(500, 500))
    foto_lib.render(f"{PREF}_{ACAO}_q{q:02d}_virilha", (h.x, h.y, 0.55), 0.6, 0, 0, res=(500, 500))
N.animation_data.action = None
