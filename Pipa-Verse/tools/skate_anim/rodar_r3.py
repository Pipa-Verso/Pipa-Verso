import bpy
B = "D:/Pipa Verse/Pipa-Verse/tools/skate_anim/"
def r(n, **k): g = {"bpy": bpy, "__name__": "__fila__"}; g.update(k); exec(open(B + n, encoding="utf-8").read(), g)
r("encostar_pes_clipe.py", ACOES_E=["mn_manual", "mn_tailslide", "mn_feeble"])
r("destorcer_pernas.py", ACOES_D=["mn_manual", "mn_tailslide", "mn_feeble"], GRAVAR=True)
r("assar_grinds.py", GRINDS_ASSAR=[("feeble", "mn_feeble", 'F', 'tras'), ("tailslide", "mn_tailslide", 'L', 'tail')])
r("assar_manuais.py")
r("gerar_ollie_v2.py")
r("destorcer_pernas.py", ACOES_D=["xl_ollie_v2", "xl_nollie_v2"], GRAVAR=True)
r("assar_aereas.py")
r("conferir_vm.py")
