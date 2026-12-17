import bpy, os, math
from mathutils import Vector
pasta = r"D:/Pipa Verse/Pipa-Verse/tools/cabelo/"
col = bpy.data.collections.get('CabeloTeste') or bpy.data.collections.new('CabeloTeste')
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
for o in list(col.objects): bpy.data.objects.remove(o)
objs = {}
for i, nome in enumerate(('cabelo_original', 'cabelo_jogo')):
    antes = set(bpy.data.objects)
    bpy.ops.wm.obj_import(filepath=pasta + nome + '.obj', forward_axis='NEGATIVE_Z', up_axis='Y')
    o = [x for x in bpy.data.objects if x not in antes][0]; o.name = nome
    for c in o.users_collection: c.objects.unlink(o)
    col.objects.link(o); o.location = (100 + i * 0.6, 0, 0); objs[nome] = o
bpy.context.view_layer.update()
for o in objs.values():
    vs = [o.matrix_world @ v.co for v in o.data.vertices]; c = sum(vs, Vector()) / len(vs); o.location -= (c - o.location) - Vector((0, 0, 0)); bpy.context.view_layer.update()
# esconde o resto para a foto
vis = {o: o.hide_get() for o in bpy.context.view_layer.objects}
for o in bpy.context.view_layer.objects:
    if o.name not in objs: o.hide_set(True)
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D'); reg = next(r for r in area.regions if r.type == 'WINDOW'); rv = area.spaces.active.region_3d
area.spaces.active.shading.type = 'SOLID'
sc = bpy.context.scene
for vista, d in (('frente', Vector((0, -1, 0.15))), ('lado', Vector((1, 0, 0.15))), ('tras', Vector((0, 1, 0.15))), ('cima', Vector((0.2, -0.3, 1)))):
    rv.view_location = Vector((100.3, 0, 0.08)); rv.view_distance = 1.3
    rv.view_rotation = (-d.normalized()).to_track_quat('-Z', 'Y')
    with bpy.context.temp_override(window=bpy.context.window_manager.windows[0], area=area, region=reg):
        sc.render.filepath = pasta + f"ver_{vista}.png"; bpy.ops.render.opengl(write_still=True, view_context=True)
for o, h in vis.items():
    try: o.hide_set(h)
    except Exception: pass
for o in objs.values(): o.hide_set(True)
for nome, o in objs.items():
    vs = [o.matrix_world @ v.co for v in o.data.vertices]; c = sum(vs, Vector()) / len(vs)
    d = sorted((v - c).length for v in vs)
    print(nome, "raio mediano", round(d[len(d)//2], 3), "p95", round(d[int(len(d)*.95)], 3), "máx", round(d[-1], 3), "caixa", tuple(round(x, 3) for x in o.dimensions))
