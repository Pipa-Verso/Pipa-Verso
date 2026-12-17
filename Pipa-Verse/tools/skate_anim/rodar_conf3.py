import bpy
B = "D:/Pipa Verse/Pipa-Verse/tools/skate_anim/"
exec(open(B + "conferir_vm.py", encoding="utf-8").read(), {"bpy": bpy, "__name__": "__fila__", "VM": ["vm_casper"]})
