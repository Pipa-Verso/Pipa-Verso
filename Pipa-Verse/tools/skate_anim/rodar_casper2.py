import bpy
B = "D:/Pipa Verse/Pipa-Verse/tools/skate_anim/"
def r(n, **k): g = {"bpy": bpy, "__name__": "__fila__"}; g.update(k); exec(open(B + n, encoding="utf-8").read(), g)
r("gerar_casper.py")
r("destorcer_pernas.py", ACOES_D=["mn_casper"], GRAVAR=True, SEM_GIRO_PE={"mn_casper": ["Left"]})
r("afastar_joelho.py", ACAO_AJ="mn_casper", MAX_AJ=40)
r("assar_manuais.py")
r("suavizar_vm.py", VM_S=["vm_manual", "vm_nose_manual", "vm_casper"])
r("tirar_salto.py", SALTOS=[("vm_manual", 12, 21)])
r("conferir_vm.py", VM=["vm_manual", "vm_nose_manual", "vm_casper"])
r("tremor_vm.py", TREM=["vm_manual", "vm_nose_manual", "vm_casper"])
