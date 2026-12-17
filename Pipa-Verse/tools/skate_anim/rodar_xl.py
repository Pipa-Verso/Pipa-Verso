import bpy
B = "D:/Pipa Verse/Pipa-Verse/tools/skate_anim/"
def r(n, **k): g = {"bpy": bpy, "__name__": "__fila__"}; g.update(k); exec(open(B + n, encoding="utf-8").read(), g)
Q = globals().get("Q") or ["kickflip", "pop_shove_it", "fs_180", "impossible"]
r("gerar_aerea_xl.py", AEREAS=Q, GERAR_ETAPA="corpo")
r("destorcer_pernas.py", ACOES_D=["xl_t_" + n for n in Q], GRAVAR=True)
for n in Q: r("afastar_joelho.py", ACAO_AJ="xl_t_" + n)
r("gerar_aerea_xl.py", AEREAS=Q, GERAR_ETAPA="shape")
r("conferir_vm.py", VM=["vm_" + n for n in Q])
