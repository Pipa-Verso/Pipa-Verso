import bpy
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/conferir_vm.py", encoding="utf-8").read(), {"bpy": bpy, "__name__": "__fila__", "VM": [a.name for a in bpy.data.actions if a.name.startswith("vm_") and not a.name.endswith("_skate") and a.name != "vm_impossible"]})
