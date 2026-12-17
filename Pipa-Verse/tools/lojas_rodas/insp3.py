import bpy, os
R = r"D:\Pipa Verse\Pipa-Verse\Elementos Lojas"
sc = bpy.context.scene
fc = bpy.data.collections.get("_Fonte_Props") or bpy.data.collections.new("_Fonte_Props")
if fc.name not in sc.collection.children: sc.collection.children.link(fc)
arqs = [r"Loja de pipas\balcao da caixa registradora.glb", r"Loja de pipas\caixa registradora.glb", r"Loja de pipas\Painel perfurado de parede.glb",
        r"Loja de pipas\lampada 1.glb", r"Loja de pipas\radio.glb", r"Loja de pipas\relogio.glb", r"Loja de pipas\ventilador.glb",
        r"banco de madeira 1.glb", r"banco de madeira 2.glb", r"Criados\manequim_pose.glb", r"engradado de plastico.glb"]
for a in arqs:
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(R, a))
    novos = set(bpy.data.objects) - antes
    base = os.path.splitext(os.path.basename(a))[0].replace(" ", "_")
    raiz = bpy.data.objects.new("SRC_" + base, None); fc.objects.link(raiz)
    for o in novos:
        for c in o.users_collection: c.objects.unlink(o)
        fc.objects.link(o)
        if o.parent is None: o.parent = raiz
    bpy.context.view_layer.update()
    import mathutils
    pts = [o.matrix_world @ mathutils.Vector(c) for o in novos if o.type == 'MESH' for c in o.bound_box]
    mn = [min(p[i] for p in pts) for i in range(3)]; mx = [max(p[i] for p in pts) for i in range(3)]
    tri = sum(len(o.data.polygons) for o in novos if o.type == 'MESH')
    print(f"{base:40s} tam=({mx[0]-mn[0]:.3f},{mx[1]-mn[1]:.3f},{mx[2]-mn[2]:.3f}) min=({mn[0]:.2f},{mn[1]:.2f},{mn[2]:.2f}) faces={tri} objs={len(novos)}")
bpy.ops.wm.save_mainfile()
