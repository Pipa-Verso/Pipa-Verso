import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar")
import foto_lib as fl; importlib.reload(fl)
manter = {'Digo_novo_malha', 'Digo_novo_rig'} | {o.name for o in bpy.data.collections['Genies_base'].objects}
for o in bpy.context.view_layer.objects:
    o.hide_set(o.name not in manter)
    o.hide_viewport = False if o.name in manter else o.hide_viewport
bpy.data.objects['Digo_novo_rig'].hide_set(True)
r = bpy.data.objects['Digo_novo_rig']
print('rig pose_position', r.data.pose_position, 'acao', r.animation_data.action.name if r.animation_data and r.animation_data.action else None)
r.data.pose_position = 'REST'
m = bpy.data.objects['Digo_novo_malha']
import mathutils
bb = [m.matrix_world @ mathutils.Vector(c) for c in m.bound_box]
print('digo bbox', [round(min(v[i] for v in bb),3) for i in range(3)], [round(max(v[i] for v in bb),3) for i in range(3)])
fl.render('lado_frente', (0.6, 0, 0.8), 3.4, 0, 0, modo='SOLID')
fl.render('lado_perfil', (0.6, 0, 0.8), 3.4, 90, 0, modo='SOLID')
