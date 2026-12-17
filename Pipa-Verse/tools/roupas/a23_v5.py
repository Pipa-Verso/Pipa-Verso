import os; os.chdir(r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import bpy, sys, importlib, time; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto, camisa, texturas, ali_23 as A; [importlib.reload(m) for m in (foto, camisa, texturas, A)]
A.fazer_paete('A2_Vestido_roxo', A.cfg_cor('roxo', z_ziper=0.98))
exec(open('a23_f4.py',encoding='utf-8').read())
exec(open('a23_f3.py',encoding='utf-8').read())
