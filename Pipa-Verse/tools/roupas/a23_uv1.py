import os; os.chdir(r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import bpy, sys, importlib; sys.path.insert(0, os.getcwd())
import texturas, ali_23 as A; [importlib.reload(m) for m in (texturas, A)]
L = A.cor_hex
A.fazer_paete('A3_Top_rosa', A.cfg_cor('top_rosa', z_ziper=1.10, var=0.12, iris=L('#E8D4FF')))
bpy.ops.wm.save_mainfile()
