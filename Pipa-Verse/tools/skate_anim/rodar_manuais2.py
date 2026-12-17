import bpy
B = "D:/Pipa Verse/Pipa-Verse/tools/skate_anim/"
def r(n, **k): g = {"bpy": bpy, "__name__": "__fila__"}; g.update(k); exec(open(B + n, encoding="utf-8").read(), g)
r("gerar_manual_v2.py")
r("gerar_casper.py")
r("destorcer_pernas.py", ACOES_D=["mn_manual", "mn_nose_manual", "mn_casper"], GRAVAR=True)
for n in ("mn_manual", "mn_nose_manual", "mn_casper"): r("afastar_joelho.py", ACAO_AJ=n, MAX_AJ=40)
r("encostar_pes_clipe.py", ACOES_E=["mn_manual", "mn_nose_manual", "mn_casper"])
r("assar_manuais.py")
r("suavizar_vm.py", VM_S=["vm_manual", "vm_nose_manual", "vm_casper"])
r("conferir_vm.py", VM=["vm_manual", "vm_nose_manual", "vm_casper"])
r("tremor_vm.py", TREM=["vm_manual", "vm_nose_manual", "vm_casper"])
