APAGAR = True
import bpy
r = bpy.data.objects["Sketchfab_model.005"]
arv = [r] + list(r.children_recursive)
print("hierarquia:", [o.name for o in arv])
fora = [o.name for o in bpy.data.objects if not o.users_scene and o not in arv]; print("fora da cena e fora da hierarquia:", fora)
for o in bpy.data.objects:
    if o.animation_data and o.animation_data.action and o.animation_data.action.name.endswith(".001"): print("usa", o.name, o.animation_data.action.name, bool(o.users_scene))
if globals().get("APAGAR"):
    for o in arv: bpy.data.objects.remove(o)
    for a in ("jg_encarar.001", "jg_parado_a_APROVADA.001"):
        x = bpy.data.actions.get(a); print(a, "usuarios agora", x.users)
        if x.users == 0: bpy.data.actions.remove(x)
    bpy.ops.wm.save_mainfile(); print("limpo:", sorted(x.name for x in bpy.data.actions if x.name.startswith("jg_")))
