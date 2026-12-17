import bpy, sys, os, math
from mathutils import Vector
from bl_ext.blender_org.mpfb.services.humanservice import HumanService
from bl_ext.blender_org.mpfb.services.targetservice import TargetService

S = sys.argv[sys.argv.index('--') + 1]
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete()

macro = TargetService.get_default_macro_info_dict()
macro.update(gender=1.0, age=0.17, muscle=0.5, weight=0.45, proportions=0.6, height=0.5)
macro['race'] = {'african': 0.5, 'caucasian': 0.4, 'asian': 0.1}
corpo = HumanService.create_human(macro_detail_dict=macro)
rig = HumanService.add_builtin_rig(corpo, 'game_engine')
print('BONES', [b.name for b in rig.data.bones])
dims = corpo.dimensions
print('DIM corpo', tuple(round(d, 3) for d in dims), 'loc', tuple(rig.location))

bpy.ops.import_scene.gltf(filepath=r'D:\Pipa Verse\Pipa-Verse\Novos NPCs\_trabalho\Menino 1\textured.glb')
hy = [o for o in bpy.context.scene.objects if o.type == 'MESH' and o != corpo][0]
mw = hy.matrix_world.copy(); hy.parent = None; hy.matrix_world = mw
bpy.context.view_layer.objects.active = hy
bpy.ops.object.select_all(action='DESELECT'); hy.select_set(True)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
zs = [v.co.z for v in hy.data.vertices]
s = 1.35 / (max(zs) - min(zs))
for v in hy.data.vertices:
    v.co.z -= min(zs)
    v.co *= s
print('DIM hy', tuple(round(d, 3) for d in hy.dimensions))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(S, 'teste_mpfb.blend'))
