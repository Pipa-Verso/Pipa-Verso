import bpy, sys, importlib
from mathutils import Matrix
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
G = bpy.data.objects["Genies"]; DV = bpy.data.objects["Digo_genies"]; DN = bpy.data.objects["Digo_novo_genies"]
lc = bpy.context.view_layer.layer_collection
def incluir(lcol):
    for c in lcol.children:
        if c.name in ("Digo", "Digo_novo"): c.exclude = False
        incluir(c)
incluir(lc)
malhas = {G: [o for o in bpy.data.objects if o.type == 'MESH' and o.find_armature() == G],
          DV: [bpy.data.objects["Digo_corpo"]], DN: [bpy.data.objects["Digo_novo_corpo"]]}
vis = set()
for arm, ms in malhas.items(): vis |= {arm.name} | {m.name for m in ms}
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in vis)
mw0 = {a: a.matrix_world.copy() for a in malhas}
G.matrix_world = Matrix.Translation((-1.0, 0, 0)); DV.matrix_world = Matrix.Identity(4); DN.matrix_world = Matrix.Translation((1.0, 0, 0))
for a in malhas:
    a.animation_data_create(); ac = bpy.data.actions["andar"]; a.animation_data.action = ac
    if a.animation_data.action_slot is None and len(ac.slots): a.animation_data.action_slot = ac.slots[0]
for q in (5, 9, 13, 17, 21, 25, 29):
    bpy.context.scene.frame_set(q)
    for a, nome, x in ((G, "genies", -1.0), (DV, "antigo", 0.0), (DN, "novo", 1.0)):
        h = a.matrix_world @ a.pose.bones["Hips"].head
        foto_lib.render(f"14_{nome}_q{q:02d}", (h.x, h.y, 0.75), 1.9, -35, 15, res=(700, 900))
for a, m in mw0.items(): a.matrix_world = m
print("ok")
