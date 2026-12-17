import bpy, sys, importlib, shutil
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import conjuntos as CJ, foto
for m in (CJ, foto): importlib.reload(m)
for n in (1, 2, 3):
    CJ.mostrar(n); G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas', f'Digo_conj{n}']
    for v in ('frente', '34', 'costas', 'lado2', '34c'): foto.ver(f'f{n}_' + v, G, v)
    foto.ver(f'f{n}_tronco', G, 'frente', perto=((0.0, 0.0, 0.88), 1.0)); foto.ver(f'f{n}_cabeca', G, '34', perto=((0.0, 0.0, 1.36), 0.55))
    foto.ver(f'f{n}_pes', G, '34', perto=((0.0, -0.04, 0.14), 0.6))
CJ.mostrar(0)
bpy.ops.wm.save_mainfile(); shutil.copy(bpy.data.filepath, bpy.data.filepath.replace('.blend', '_v14_conjuntos_bones_2026-10-30.blend'))
print('ok')
