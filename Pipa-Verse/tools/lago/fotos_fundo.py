import bpy
from mathutils import Vector
CODE = open("D:/Pipa Verse/Pipa-Verse/tools/lago/foto_camera.py", encoding="utf-8").read()
def f(**k):
    g = {"bpy": bpy, "COR": "MATERIAL"}; g.update(k); exec(compile(CODE, "f", "exec"), g)
ag = bpy.data.objects["Lago_agua"]; ag.hide_render = True; ag.hide_viewport = True
O = bpy.data.collections["Fundo_lago"].all_objects
def perto(prefixo, ref=Vector((-95, -236, 0))):
    return min((o for o in O if o.name.startswith(prefixo)), key=lambda o: (o.location.xy - ref.xy).length)
fi = perto("FitaDagua"); el = perto("Elodea"); pd = max((o for o in O if o.name.startswith("Pedra")), key=lambda o: o.scale.x)
for nome, o, dist, alt in (("fundo_fita", fi, 2.2, 0.6), ("fundo_elodea", el, 1.6, 0.5), ("fundo_pedra", pd, 3.5, 1.2)):
    c = o.matrix_world.translation
    f(VISTA="persp", FOTO=nome, MODO="MATERIAL", POS=tuple(c + Vector((dist, -dist * 0.6, alt))), ALVO=tuple(c + Vector((0, 0, 0.5 if "pedra" not in nome else 0.2))))
f(VISTA="persp", FOTO="fundo_geral", MODO="MATERIAL", POS=(-60, -200, 14), ALVO=(-100, -240, -3))
ag.hide_render = False; ag.hide_viewport = False
print("fotos:", fi.name, el.name, pd.name, pd.scale.x)
