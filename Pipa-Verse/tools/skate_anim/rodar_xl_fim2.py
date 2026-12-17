import bpy
B = "D:/Pipa Verse/Pipa-Verse/tools/skate_anim/"
def r(n, **k): g = {"bpy": bpy, "__name__": "__fila__"}; g.update(k); exec(open(B + n, encoding="utf-8").read(), g)
Q = ["kickflip", "heelflip", "pop_shove_it", "shove_360", "varial_kickflip", "varial_heelflip", "hardflip", "inward_heelflip",
     "tre_flip", "laser_flip", "double_kickflip", "impossible", "nollie", "fs_180", "bs_180", "bigspin"]
r("gerar_ollie_v2.py")
r("destorcer_pernas.py", ACOES_D=["xl_ollie_v2", "xl_nollie_v2"], GRAVAR=True)
r("gerar_aerea_xl.py", AEREAS=["nollie"], GERAR_ETAPA="corpo")
r("destorcer_pernas.py", ACOES_D=["xl_t_nollie"], GRAVAR=True)
r("afastar_joelho.py", ACAO_AJ="xl_t_nollie")
r("gerar_aerea_xl.py", AEREAS=Q, GERAR_ETAPA="shape", DEPURAR=True)
r("conferir_vm.py", VM=["vm_" + n for n in Q])
