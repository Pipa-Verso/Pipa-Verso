import bpy
B = "D:/Pipa Verse/Pipa-Verse/tools/skate_anim/"
exec(open(B + "gerar_grind_lado.py", encoding="utf-8").read(), {"bpy": bpy, "__name__": "__fila__"})
exec(open(B + "destorcer_pernas.py", encoding="utf-8").read(), {"bpy": bpy, "__name__": "__fila__", "ACOES_D": ["mn_smith", "mn_feeble", "mn_crooked"], "GRAVAR": True})
exec(open(B + "assar_grinds.py", encoding="utf-8").read(), {"bpy": bpy, "__name__": "__fila__", "GRINDS_ASSAR": [("smith", "mn_smith", 'F', 'tras'), ("feeble", "mn_feeble", 'F', 'tras'), ("crooked", "mn_crooked", 'F', 'frente'), ("grind_50_50", "mn_5050", 'F', 'trucks'), ("grind_5_0", "mn_5_0", 'F', 'tras'), ("nosegrind", "mn_nosegrind", 'F', 'frente')]})
exec(open(B + "conferir_vm.py", encoding="utf-8").read(), {"bpy": bpy, "__name__": "__fila__", "VM": ["vm_smith", "vm_feeble", "vm_crooked", "vm_grind_50_50", "vm_grind_5_0", "vm_nosegrind"]})
