import bpy
from mathutils import Vector as V
F = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Animais\Onca\Onca.fbx"
tipos = ("objects", "meshes", "armatures", "actions", "materials", "images", "collections")
antes = {t: set(getattr(bpy.data, t)) for t in tipos}
win = bpy.context.window; cena0 = win.scene
s = bpy.data.scenes.new("verif_onca"); win.scene = s
try:
    bpy.ops.import_scene.fbx(filepath=F, global_scale=1.0)
    novos = [o for o in bpy.data.objects if o not in antes["objects"]]
    arm = [o for o in novos if o.type == 'ARMATURE'][0]; ms = [o for o in novos if o.type == 'MESH']
    acs = [a for a in bpy.data.actions if a not in antes["actions"]]
    print("clipes:", [(a.name, tuple(int(x) for x in a.frame_range)) for a in acs])
    dg = bpy.context.evaluated_depsgraph_get()
    for nome in [a for a in acs if a.name.endswith(("Parado", "Andar", "Deitado", "Encarar")) or "Parado" in a.name or "Andar" in a.name][:4]:
        arm.animation_data.action = nome; s.frame_set(int(nome.frame_range[0]) + 1); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
        pts = []
        for o in ms:
            e = o.evaluated_get(dg); pts += [e.matrix_world @ v.co for v in e.data.vertices]
        mn = V((min(p[i] for p in pts) for i in range(3))); mx = V((max(p[i] for p in pts) for i in range(3)))
        print(nome.name, "min", tuple(round(x,3) for x in mn), "max", tuple(round(x,3) for x in mx))
finally:
    win.scene = cena0
    for t in tipos:
        col = getattr(bpy.data, t)
        for x in [x for x in col if x not in antes[t]]:
            try: col.remove(x)
            except Exception as ex: print("nao removi", t, x.name, ex)
    bpy.data.scenes.remove(s)
    print("limpo; objetos", len(bpy.data.objects))
