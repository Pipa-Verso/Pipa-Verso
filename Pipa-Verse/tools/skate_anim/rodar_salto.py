import bpy
B = "D:/Pipa Verse/Pipa-Verse/tools/skate_anim/"
def r(n, **k): g = {"bpy": bpy, "__name__": "__fila__"}; g.update(k); exec(open(B + n, encoding="utf-8").read(), g)
r("tirar_salto.py", SALTOS=[("vm_grind_50_50", 25, 30), ("vm_manual", 12, 21)])
r("conferir_vm.py", VM=["vm_grind_50_50", "vm_manual"])
r("tremor_vm.py", TREM=["vm_grind_50_50", "vm_manual"])
