# confere o glb alterado: importa ao lado (x = 90) e fotografa
import bpy, os
from mathutils import Vector
R = r"D:\Pipa Verse\Pipa-Verse"
for nome, x in (("Praca_Casa2.glb", 90), ("Praca_Casa2_LOD1.glb", 135)):
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(R, "PipaVerse-Unity63", "Assets", "PipaVerse", "Cenario", "CasasNovas", nome))
    col = bpy.data.collections.new("glb_" + nome); bpy.context.scene.collection.children.link(col)
    for o in [o for o in bpy.data.objects if o not in antes]:
        for c in o.users_collection: c.objects.unlink(o)
        col.objects.link(o)
        if o.parent is None: o.location.x += x
    print(nome, [m.name for m in bpy.data.materials if 'Grama' in m.name])
cena = bpy.context.scene; cam = cena.objects["CAM_foto"]
win = bpy.context.window_manager.windows[0]; area = max(win.screen.areas, key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]
def foto(n, pos, alvo):
    cam.location = pos; cam.rotation_euler = (Vector(alvo) - Vector(pos)).to_track_quat('-Z', 'Y').to_euler()
    cena.render.filepath = os.path.join(R, "tools", "casas_novas", "grama_mansao", n + ".png")
    with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
foto("glb_final_alto", Vector((112, -75, 55)), Vector((112, 0.6, 3)))
foto("glb_final_olho", Vector((102, -11, 3.5)), Vector((95, 4, 1.7)))
