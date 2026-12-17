import os; os.chdir(r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import bpy, sys, importlib; sys.path.insert(0, os.getcwd())
import texturas, ali_23 as A; [importlib.reload(m) for m in (texturas, A)]
L = A.cor_hex
A.fazer_paete('A3_Top_rosa', A.cfg_cor('top_rosa', z_ziper=1.10, var=0.12, iris=L('#E8D4FF')))
A.fazer_paete('A3_Top_prata', A.cfg_cor('top_prata', z_ziper=1.10, var=0.18, iris=L('#E6DDF4')))
A.fazer_paete('A3_Saia_prata', A.cfg_cor('saia_prata', var=0.15, iris=L('#E0E4F2')))
A.fazer_paete('A3_Saia_rosa', A.cfg_cor('saia_rosa', var=0.15, iris=L('#FF8FC4')))
bpy.ops.wm.save_mainfile()
