import bpy, sys, importlib, mathutils; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import foto; importlib.reload(foto)
ico = bpy.data.objects.get('Icosphere')
if ico: ico.hide_set(True); ico.hide_render = True
d = bpy.data.objects['Digo_novo_malha']
dg = bpy.context.evaluated_depsgraph_get(); m = d.evaluated_get(dg).to_mesh()
zs = [(d.matrix_world @ v.co) for v in m.vertices]; d.evaluated_get(dg).to_mesh_clear()
print('digo malha: z', round(min(p.z for p in zs), 3), round(max(p.z for p in zs), 3), 'x', round(min(p.x for p in zs), 3), round(max(p.x for p in zs), 3))
C = ['Digo_genies', 'Esqueleto_Esq_Digo_genies', 'Referencia_Digo_atual']
foto.ver('f1_frente', C, 'frente', folga=1.05)
foto.ver('f1_lado', C, 'lado', folga=1.05)
