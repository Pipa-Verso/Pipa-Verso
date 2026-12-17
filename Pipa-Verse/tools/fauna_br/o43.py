import bpy, math
from mathutils import Vector as V, Euler
o = bpy.data.objects["Object_43"]; sc = bpy.context.scene
for c in bpy.data.collections: c.hide_viewport = (c.name != "Onca")
g = bpy.data.objects["mesh_0"]; g.hide_set(True)
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False
c = o.matrix_world.translation
r3.view_location = c; r3.view_distance = 0.08; r3.view_rotation = Euler([math.radians(a) for a in (70, 0, 40)]).to_quaternion()
sc.render.filepath = r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\o43_so.png"
with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
g.hide_set(False); sp.overlay.show_overlays = True
print("mat", o.data.materials[0].name, [n.type for n in o.data.materials[0].node_tree.nodes] if o.data.materials[0].use_nodes else "")
