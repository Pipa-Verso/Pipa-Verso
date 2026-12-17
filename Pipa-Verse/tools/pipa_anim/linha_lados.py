import bpy
ln = bpy.data.objects["linha_empinar"]
ad = ln.data.animation_data or ln.data.animation_data_create()
ad.action = bpy.data.actions["linha_empinar_lados_APROVADA"]
if hasattr(ad, "action_slot") and ad.action_slots if hasattr(ad, "action_slots") else False:
    pass
try:
    if ad.action_slot is None and len(ad.action.slots): ad.action_slot = ad.action.slots[0]
except Exception as e: print("slot", e)
print("linha", ad.action.name, getattr(ad, "action_slot", None))
