JOBS = [('A6_Jaqueta_Lilas','A6_Jaqueta_Lilas','ali_6','lilas','jaqueta'), ('A6_Jaqueta_Verde','A6_Jaqueta_Verde','ali_6','verde','jaqueta'), ('A6_Jaqueta_Azul','A6_Jaqueta_Azul','ali_6','azul','jaqueta')]
import bpy, sys, importlib, time; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import texturas, ali_1, ali_6, ali_11
for m in (texturas, ali_1, ali_6, ali_11): importlib.reload(m)
t = time.time()
for NOME, SRC, MOD, VARI, TIPO in JOBS:
    if NOME != SRC: ali_1.copia(SRC, NOME)
    o = bpy.data.objects[NOME]
    if MOD == 'ali_6' and TIPO == 'jaqueta': ali_6.atributos_jaqueta(o)
    if MOD == 'ali_6' and TIPO == 'calca': ali_6.atributos_calca(o)
    if MOD == 'ali_1': ali_1.assar_peca(NOME, VARI, TIPO)
    elif MOD == 'ali_6': ali_6.assar(NOME, VARI, TIPO)
    else: ali_11.assar(NOME, VARI, TIPO)
    bpy.ops.wm.save_mainfile()
    print(NOME, 'tempo', round(time.time() - t), 's')
