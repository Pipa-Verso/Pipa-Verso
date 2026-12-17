import bpy
B = "D:/Pipa Verse/Pipa-Verse/tools/skate_anim/"
exec(open(B + "encostar_pes_clipe.py", encoding="utf-8").read(), {"bpy": bpy, "__name__": "__fila__", "ACOES_E": ["mn_manual", "mn_casper"]})
exec(open(B + "destorcer_pernas.py", encoding="utf-8").read(), {"bpy": bpy, "__name__": "__fila__", "ACOES_D": ["mn_manual", "mn_casper"], "GRAVAR": True})
exec(open(B + "assar_manuais.py", encoding="utf-8").read(), {"bpy": bpy, "__name__": "__fila__"})
exec(open(B + "conferir_vm.py", encoding="utf-8").read(), {"bpy": bpy, "__name__": "__fila__", "VM": ["vm_manual", "vm_nose_manual", "vm_casper"]})
