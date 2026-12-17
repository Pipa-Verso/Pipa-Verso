import bpy
B = "D:/Pipa Verse/Pipa-Verse/tools/skate_anim/"
def r(n, **k): g = {"bpy": bpy, "__name__": "__fila__"}; g.update(k); exec(open(B + n, encoding="utf-8").read(), g)
Q = ["kickflip", "heelflip", "pop_shove_it", "shove_360", "varial_kickflip", "varial_heelflip", "hardflip", "inward_heelflip",
     "tre_flip", "laser_flip", "double_kickflip", "impossible", "nollie", "fs_180", "bs_180", "bigspin"]
#r("abrir_coxa_ar.py", ACAO_AC="xl_t_tre_flip", QUADROS_AC=range(5, 11))
r("gerar_aerea_xl.py", AEREAS=Q, GERAR_ETAPA="shape")
r("conferir_vm.py", VM=["vm_" + n for n in Q])
