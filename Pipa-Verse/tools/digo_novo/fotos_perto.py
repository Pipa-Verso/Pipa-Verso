import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
PEDIDOS = globals().get("PEDIDOS", [("andar", 26), ("idle_peso", 73), ("andar", 12), ("correr", 9)])
PREF = globals().get("PREF", "07")
N = bpy.data.objects["Digo_novo_genies"]; C = bpy.data.objects["Digo_novo_corpo"]; N.animation_data_create()
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (N.name, C.name))
for nome, q in PEDIDOS:
    a = bpy.data.actions[nome]; N.animation_data.action = a
    if N.animation_data.action_slot is None and len(a.slots): N.animation_data.action_slot = a.slots[0]
    bpy.context.scene.frame_set(q)
    P = lambda b: N.matrix_world @ N.pose.bones[b].head
    for L, yaw in (("Left", 60), ("Right", -60)):
        o = P(f"{L}Arm"); foto_lib.render(f"{PREF}_{nome}{q}_ombro{L[0]}", o, 0.75, yaw, 5, res=(700, 700))
    foto_lib.render(f"{PREF}_{nome}{q}_queixo", P("Head"), 0.6, 20, 0, res=(700, 700))
    foto_lib.render(f"{PREF}_{nome}{q}_pes", (P("LeftFoot") + P("RightFoot")) / 2, 0.9, 70, 10, res=(700, 700))
    foto_lib.render(f"{PREF}_{nome}{q}_quadril", P("Hips"), 0.9, 200, 5, res=(700, 700))
N.animation_data.action = None
