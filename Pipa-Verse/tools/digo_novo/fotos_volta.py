import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
PEDIDOS = globals().get("PEDIDOS", [("andar", 26), ("idle_peso", 73), ("acenar", 9), ("correr", 9), ("andar", 4)])
N = bpy.data.objects["Digo_novo_genies"]; C = bpy.data.objects["Digo_novo_corpo"]; N.animation_data_create()
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (N.name, C.name))
for nome, q in PEDIDOS:
    a = bpy.data.actions[nome]; N.animation_data.action = a
    if N.animation_data.action_slot is None and len(a.slots): N.animation_data.action_slot = a.slots[0]
    bpy.context.scene.frame_set(q); h = N.matrix_world @ N.pose.bones["Hips"].head
    for v, (yaw, pit) in {"frente": (0, 0), "lado": (90, 0), "costas": (180, 0), "lado2": (270, 0), "cima": (20, 60)}.items():
        foto_lib.render(f"10_{nome}{q}_{v}", (h.x, h.y, 0.85), 1.9, yaw, pit, res=(800, 1000))
N.animation_data.action = None
