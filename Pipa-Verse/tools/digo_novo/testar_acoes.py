# Digo novo (esqueleto Genies) tocando ações do JOGADOR, sem cópia nem ajuste; fotos de 4 quadros × 2 vistas por ação.
import bpy, sys, importlib
from mathutils import Matrix
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
ACOES = globals().get("ACOES", ["idle_peso", "andar", "acenar"])
N = bpy.data.objects["Digo_novo_genies"]; C = bpy.data.objects["Digo_novo_corpo"]; N.animation_data_create()
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (N.name, C.name))
N.matrix_world = Matrix.Identity(4); N.animation_data_create()
sc = bpy.context.scene
for nome in ACOES:
    a = bpy.data.actions[nome]
    ossos = {fc.data_path.split('"')[1] for fc in a.fcurves if fc.data_path.startswith("pose.bones")} if hasattr(a, "fcurves") else set()
    N.animation_data.action = a
    if N.animation_data.action_slot is None and len(a.slots): N.animation_data.action_slot = a.slots[0]
    f0, f1 = int(a.frame_range[0]), int(a.frame_range[1])
    for k, q in enumerate([f0 + (f1 - f0) * i // 4 for i in range(4)]):
        sc.frame_set(q)
        # acompanha o quadril (andar sai do lugar)
        h = N.matrix_world @ N.pose.bones["Hips"].head
        foto_lib.render(f"03_{nome}_q{k}_frente", (h.x, h.y, 0.8), 2.4, 0, 5)
        foto_lib.render(f"03_{nome}_q{k}_34", (h.x, h.y, 0.8), 2.4, 35, 10)
    print(nome, "quadros", f0, f1)
