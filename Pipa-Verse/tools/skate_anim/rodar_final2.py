import bpy
B = "D:/Pipa Verse/Pipa-Verse/tools/skate_anim/"
def r(n, **k): g = {"bpy": bpy, "__name__": "__fila__"}; g.update(k); exec(open(B + n, encoding="utf-8").read(), g)
G_ = ["grind_50_50", "grind_5_0", "nosegrind", "smith", "feeble", "crooked", "boardslide", "lipslide", "tailslide", "darkslide"]
r("assar_grinds.py"); r("assar_manuais.py")
r("abrir_coxa_ar.py", ACAO_AC="vm_impossible", QUADROS_AC=range(5, 11))
r("suavizar_vm.py")
r("conferir_vm.py")
r("tremor_vm.py")
