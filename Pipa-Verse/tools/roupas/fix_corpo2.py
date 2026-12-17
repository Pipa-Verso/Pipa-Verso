import bpy
for s in ('F', 'M'):
    for k in ('9_sobrancelha', '10_cilios'):
        m = bpy.data.materials[f'Corpo_{s}_{k}']; b = m.node_tree.nodes['Principled BSDF']
        b.inputs['Base Color'].default_value = (0.045, 0.028, 0.018, 1.0)
    for k in ('3_pele', '6_pele'):
        m = bpy.data.materials[f'Corpo_{s}_{k}']
        try: m.surface_render_method = 'DITHERED'
        except Exception: pass
        m.blend_method = 'OPAQUE'
print('ok corpos')
import foto
foto.hdri()
foto.ver('dbg_rostoM', ['Corpo_M', 'Policial'], 'frente', perto=((1.2, -0.02, 1.30), 0.5))
