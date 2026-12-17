import bpy, os
from mathutils import Vector
L = "D:/Pipa Verse/Pipa-Verse/Elementos Lojas/"
ARQ = {"varetas": L + "Criados/varetas_bambu.glb", "seda": L + "Criados/papel_seda.glb", "linha": L + "Criados/cones_linha.glb",
       "cola": L + "Loja de pipas/tubo de cola.glb", "colab": L + "Loja de pipas/cola bastao.glb", "tesoura": L + "Loja de pipas/tesoura grande.glb",
       "painel": L + "Loja de pipas/Painel perfurado de parede.glb", "eng_mad": L + "engradado de madeira.glb", "eng_pla": L + "engradado de plastico.glb",
       "banco": L + "banco de madeira 1.glb", "cesto": L + "Loja de pipas/cesto redondo.glb", "lampada": L + "Loja de pipas/lampada 1.glb",
       "radio": L + "Loja de pipas/radio.glb", "filtro": L + "filtro de barro.glb"}
col = bpy.data.collections.get("Oficina_assets") or bpy.data.collections.new("Oficina_assets")
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
x = -40.0
for k, p in ARQ.items():
    if bpy.data.objects.get("OF_" + k): continue
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=p)
    novos = [o for o in bpy.data.objects if o not in antes]
    raiz = bpy.data.objects.new("OF_" + k, None); col.objects.link(raiz)
    for o in novos:
        for c in o.users_collection: c.objects.unlink(o)
        col.objects.link(o)
        if o.parent is None: o.parent = raiz
    raiz.location = (x, 40.0, 0.0); x += 1.2
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in novos if o.type == 'MESH' for c in o.bound_box]
    d = [round(max(q[i] for q in pts) - min(q[i] for q in pts), 3) for i in range(3)] if pts else None
    print(k, "medidas", d)
bpy.ops.wm.save_mainfile()
