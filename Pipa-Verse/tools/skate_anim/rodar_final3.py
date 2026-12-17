import bpy
B = "D:/Pipa Verse/Pipa-Verse/tools/skate_anim/"
def r(n, **k): g = {"bpy": bpy, "__name__": "__fila__"}; g.update(k); exec(open(B + n, encoding="utf-8").read(), g)
Q = ["kickflip", "heelflip", "pop_shove_it", "shove_360", "varial_kickflip", "varial_heelflip", "hardflip", "inward_heelflip",
     "tre_flip", "laser_flip", "double_kickflip", "impossible", "nollie", "fs_180", "bs_180", "bigspin"]
r("gerar_aerea_xl.py", AEREAS=Q, GERAR_ETAPA="corpo")
r("destorcer_pernas.py", ACOES_D=["xl_t_" + n for n in Q], GRAVAR=True)
for n in Q: r("afastar_joelho.py", ACAO_AJ="xl_t_" + n, MAX_AJ=40)
r("abrir_coxa_ar.py", ACAO_AC="xl_t_tre_flip", QUADROS_AC=range(5, 11))
r("abrir_coxa_ar.py", ACAO_AC="xl_t_impossible", QUADROS_AC=range(5, 11))
r("gerar_aerea_xl.py", AEREAS=Q, GERAR_ETAPA="shape")
r("assar_grinds.py"); r("assar_manuais.py")
r("suavizar_vm.py")
r("tirar_salto.py", SALTOS=[("vm_grind_50_50", 25, 30), ("vm_manual", 12, 21)])
r("conferir_vm.py")
r("tremor_vm.py", TREM=None)
