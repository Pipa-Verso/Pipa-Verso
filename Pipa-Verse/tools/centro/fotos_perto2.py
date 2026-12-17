import bpy, json, math
from mathutils import Vector
CODE = open(r"D:\Pipa Verse\Pipa-Verse\tools\centro\foto_camera.py", encoding="utf-8").read()
def foto(nome, pos, alvo):
    exec(compile(CODE, "foto_camera.py", "exec"), {"bpy": bpy, "VISTA": "persp", "FOTO": nome, "POS": pos, "ALVO": alvo})
bpy.context.view_layer.update()
arv = bpy.data.collections["Arvores"]; arv.hide_render = True
lc = bpy.context.view_layer.layer_collection.children["Centro"].children["Arvores"]; lc.hide_viewport = True
e = bpy.data.objects["EscadaMao.001"]; w = e.matrix_world
fr = w.to_3x3() @ Vector((0, -1, 0)); t = w.translation
foto("perto_escada", tuple(t + fr * 6 + Vector((2.5, 0, 3.5))), tuple(t + Vector((0, 0, 3.8))))
foto("perto_escada_topo", tuple(t + fr * 3 + Vector((1.5, 0, 9.5))), tuple(t + Vector((0, 0, 7.2))))
p = bpy.data.objects["Poste_005"]; t = p.matrix_world.translation
foto("perto_poste", tuple(t + Vector((9, -9, 5))), tuple(t + Vector((0, 0, 5))))
lc.hide_viewport = False; arv.hide_render = False
pal = [o for o in bpy.data.objects if o.name.startswith("Palmeira_")]
print("palmeiras", len(pal), "ex", pal[0].data.name, tuple(round(x,2) for x in pal[0].location), tuple(round(x,2) for x in pal[0].scale))
t = pal[0].matrix_world.translation
foto("perto_palmeira", tuple(t + Vector((10, -10, 4))), tuple(t + Vector((0, 0, 4))))
