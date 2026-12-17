JOBS = [('A6_Calca_Verde','A1_Calca','ali_6','verde'), ('A6_Calca_Azul','A1_Calca','ali_6','azul')]
import bpy, sys, importlib, time; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import texturas, ali_1, ali_6
for m in (texturas, ali_1, ali_6): importlib.reload(m)
t = time.time()
for NOME, FONTE, MOD, VARI in JOBS:
    o = bpy.data.objects[NOME]; src = bpy.data.objects[FONTE]
    velho = o.data
    for m in [m for m in o.modifiers]: o.modifiers.remove(m)
    o.parent = None; o.matrix_world.identity(); o.vertex_groups.clear()
    o.data = src.data.copy(); o.data.name = NOME
    if velho.users == 0: bpy.data.meshes.remove(velho)
    uv = FONTE == 'A1_Calca_novo'
    if MOD == 'ali_1':
        ali_1.atributos_calca(o); ali_1.assar_peca(NOME, VARI, 'calca', uv=uv)
    else:
        ali_6.atributos_calca(o); ali_6.assar(NOME, VARI, 'calca', uv=uv)
    print(NOME, 'faces', len(o.data.polygons), 'tempo', round(time.time() - t), 's')
    bpy.ops.wm.save_mainfile()
