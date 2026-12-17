JOBS = [('A11_Moletom','A11_Moletom','ali_11','rosa','moletom'), ('A11_Moletom_Verde','A11_Moletom_Verde','ali_11','verde','moletom'), ('A11_Moletom_Amarelo','A11_Moletom_Amarelo','ali_11','amarelo','moletom')]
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
