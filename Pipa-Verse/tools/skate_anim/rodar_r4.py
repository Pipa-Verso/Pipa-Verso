import bpy
B = "D:/Pipa Verse/Pipa-Verse/tools/skate_anim/"
def r(n, **k): g = {"bpy": bpy, "__name__": "__fila__"}; g.update(k); exec(open(B + n, encoding="utf-8").read(), g)
r("encostar_pes_clipe.py", ACOES_E=["xl_ollie_v2", "xl_nollie_v2"])
r("assar_aereas.py")
r("assar_grinds.py"); r("assar_manuais.py")
r("conferir_vm.py", VM=[a.name for a in bpy.data.actions if a.name.startswith("vm_") and not a.name.endswith("_skate") and a.name != "vm_impossible"])
