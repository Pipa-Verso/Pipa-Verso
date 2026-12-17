import bpy
B = "D:/Pipa Verse/Pipa-Verse/tools/skate_anim/"
exec(open(B + "gerar_grind_lado.py", encoding="utf-8").read(), {"bpy": bpy, "__name__": "__fila__", "GL": [("mn_feeble", "mn_5_0", 'tras', 12.0, 6.0, 20.0, -1)]})
exec(open(B + "destorcer_pernas.py", encoding="utf-8").read(), {"bpy": bpy, "__name__": "__fila__", "ACOES_D": ["mn_feeble"], "GRAVAR": True})
exec(open(B + "assar_grinds.py", encoding="utf-8").read(), {"bpy": bpy, "__name__": "__fila__", "GRINDS_ASSAR": [("feeble", "mn_feeble", 'F', 'tras')]})
exec(open(B + "conferir_vm.py", encoding="utf-8").read(), {"bpy": bpy, "__name__": "__fila__", "VM": ["vm_feeble"]})
