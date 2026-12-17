import bpy
B = "D:/Pipa Verse/Pipa-Verse/tools/skate_anim/"
def r(n, **k): g = {"bpy": bpy, "__name__": "__fila__"}; g.update(k); exec(open(B + n, encoding="utf-8").read(), g)
r("suavizar_vm.py")
r("conferir_vm.py")
r("tremor_vm.py")
