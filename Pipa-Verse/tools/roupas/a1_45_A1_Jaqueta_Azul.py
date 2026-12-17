NOME, VARI, TIPO = 'A1_Jaqueta_Azul', 'azul', 'jaqueta'
import bpy, sys, importlib, time; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import texturas, ali_1; importlib.reload(texturas); importlib.reload(ali_1)
t = time.time()
src = 'A1_Jaqueta' if TIPO == 'jaqueta' else 'A1_Calca'
if NOME != src: ali_1.copia(src, NOME)
ali_1.assar_peca(NOME, VARI, TIPO)
bpy.ops.wm.save_mainfile()
print('tempo', round(time.time() - t), 's')
