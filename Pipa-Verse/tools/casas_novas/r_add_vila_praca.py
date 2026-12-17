# Acrescenta na prévia as casas da Vila dos lotes da Praça que sobraram (plano_quadras_praca_cheia.json, índice >= 488).
import bpy, json, math
P = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\casas_novas\plano_quadras_praca_cheia.json", encoding="utf-8"))
col = bpy.data.collections["Quadras_Casas_Novas"]
for o in [o for o in col.objects if o.name.startswith("QV_")]: bpy.data.objects.remove(o)
for j, c in enumerate(P["casas"][488:], 488):
    e = bpy.data.objects.new(f"QV_{j:03d}_{c['modelo']}_c{c['cor']}", None); e.instance_type = 'COLLECTION'
    e.instance_collection = bpy.data.collections.get(f"VAR_{c['modelo']}_{c['cor']}") if c["cor"] else bpy.data.collections["MOD_" + c["modelo"]]
    e.location = (c["x"], c["y"], 0.03); e.rotation_euler = (0, 0, math.radians(c["yaw"])); col.objects.link(e)
print("acrescentadas", len(P["casas"]) - 488)
