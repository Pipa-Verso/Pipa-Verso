import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
PEDIDOS = globals().get("PEDIDOS", [("andar", 12), ("andar", 27), ("correr", 9), ("idle_peso", 57)])
N = bpy.data.objects["Digo_novo_genies"]; C = bpy.data.objects["Digo_novo_corpo"]; N.animation_data_create()
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (N.name, C.name))
for nome, q in PEDIDOS:
    a = bpy.data.actions[nome]; N.animation_data.action = a
    if N.animation_data.action_slot is None and len(a.slots): N.animation_data.action_slot = a.slots[0]
    bpy.context.scene.frame_set(q)
    h = N.matrix_world @ N.pose.bones["Hips"].head
    foto_lib.render(f"06_{nome}_q{q}_34", (h.x, h.y, 0.8), 2.0, 35, 5)
    foto_lib.render(f"06_{nome}_q{q}_lado", (h.x, h.y, 0.8), 2.0, 90, 5)
    foto_lib.render(f"06_{nome}_q{q}_tras", (h.x, h.y, 0.8), 2.0, 200, 5)
N.animation_data.action = None
