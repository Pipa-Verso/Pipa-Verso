import bpy, sys, importlib
from mathutils import Matrix
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
def incluir(l):
    for c in l.children:
        if c.name in ("Digo_original", "Digo_novo_original", "Digo_novo"): c.exclude = False
        incluir(c)
incluir(bpy.context.view_layer.layer_collection)
DV = bpy.data.objects["Digo_rig"]; MV = bpy.data.objects["char1.001"]; DN = bpy.data.objects["Digo_novo_rig"]; MN = bpy.data.objects["Digo_novo_malha"]
print("mods novo", [(m.type, m.object.name if getattr(m, "object", None) else "") for m in MN.modifiers], "pai", MN.parent)
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (DV.name, MV.name, DN.name, MN.name))
DV.matrix_world = Matrix.Identity(4); DN.matrix_world = Matrix.Translation((1.2, 0, 0))
ACOES = globals().get("ACOES", ["andar_cmu", "correr_cmu", "acenar_cmu", "espera_cmu"])
for nome in ACOES:
    a = bpy.data.actions[nome]
    for r in (DV, DN):
        r.animation_data_create(); r.animation_data.action = a
        if r.animation_data.action_slot is None and len(a.slots): r.animation_data.action_slot = a.slots[0]
    f0, f1 = int(a.frame_range[0]), int(a.frame_range[1])
    for k in range(4):
        q = f0 + (f1 - f0) * k // 4; bpy.context.scene.frame_set(q)
        for r, n in ((DV, "antigo"), (DN, "novo")):
            h = r.matrix_world @ r.pose.bones["Hips"].head
            foto_lib.render(f"15_{nome}_{k}_{n}", (h.x, h.y, 0.75), 1.9, -35, 15, res=(700, 900))
for r in (DV, DN): r.animation_data.action = None
