import bpy, math
from mathutils import Quaternion, Vector
arm = bpy.data.objects['Genies']; P = arm.pose.bones; sc = bpy.context.scene
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D'); reg = next(r for r in area.regions if r.type == 'WINDOW'); rv = area.spaces.active.region_3d
arm.animation_data.action = bpy.data.actions['gesto_celular']; sc.frame_set(globals().get('Q', 0)); bpy.context.view_layer.update()
cel = bpy.data.objects['Celular']; c = cel.matrix_world.translation
Z = cel.matrix_world.to_3x3().col[2].normalized(); X = cel.matrix_world.to_3x3().col[0].normalized()
for nome, d in (('tela', Z), ('costas', -Z), ('lado', X), ('olhos', None)):
    if d is None:
        olhos = arm.matrix_world @ ((P['Head'].head + P['Head'].tail) / 2); d = (olhos - c).normalized() + Vector((0, 0, 0.3)); d.normalize()
    rv.view_location = c; rv.view_distance = 0.28 if nome != 'olhos' else 1.2
    rv.view_rotation = (-d).to_track_quat('-Z', 'Y')
    with bpy.context.temp_override(window=bpy.context.window_manager.windows[0], area=area, region=reg):
        sc.render.filepath = r"D:/Pipa Verse/Pipa-Verse/tools/animacao/gestos/fotos/cel_" + nome + ".png"
        bpy.ops.render.opengl(write_still=True, view_context=True)
print("ok")
