import bpy
for n in ("PF_Shop_ReeloPipas", "SIGN_ReeloPipas", "FACADE_ReeloPipas", "Painel", "Parede_Alta", "Marquise_Frente", "Expositor_Travessa"):
    o = bpy.data.objects.get(n)
    if o: print(n, "pai", o.parent.name if o.parent else None, "mundo", tuple(round(v, 2) for v in o.matrix_world.translation), "visível", o.visible_get(), "cols", [c.name for c in o.users_collection])
    else: print(n, "NÃO EXISTE")
print("coleções:", [(c.name, len(c.objects), c.hide_viewport) for c in bpy.data.collections])
