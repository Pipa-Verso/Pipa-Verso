NOME, VARI, TIPO = 'A1_Jaqueta', 'rosa', 'jaqueta'
import bpy, sys, importlib, time; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import texturas, ali_1; importlib.reload(texturas); importlib.reload(ali_1)
t = time.time()
ali_1.assar_peca(NOME, VARI, TIPO)
bpy.ops.wm.save_mainfile()
print('tempo', round(time.time() - t), 's')
