PRM_A = dict(CAB_BAIXA=5.0, DBG_F=5, REP=1)
import math
F = r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\jg_andar.py"
ns = dict(PRM_A); ns["DROP_"] = None
exec(open(F, encoding="utf-8").read(), ns)
