# Põe as casas de plano_bairros.json (Praça do Vento + Laje Nova) como instâncias, na cota do patamar de cada uma.
import bpy, json, math
R = r"D:\Pipa Verse\Pipa-Verse"
PLANO = json.load(open(R + r"\tools\casas_novas\plano_bairros_APROVADO_2026-10-16.json", encoding="utf-8"))
old = bpy.data.collections.get("Bairros_Casas_Novas")
if old: bpy.data.batch_remove(list(old.all_objects) + [old])
col = bpy.data.collections.new("Bairros_Casas_Novas"); bpy.context.scene.collection.children.link(col)
for m in ("Predio1", "Praca_Casa2"):
    bpy.data.collections["MOD_" + m].instance_offset = bpy.data.objects["CASA_" + m].location.copy()
for j, c in enumerate(PLANO["casas"]):
    nome_var = f"VAR_{c['modelo']}_{c['cor']}"
    e = bpy.data.objects.new(f"BN_{j:03d}_{c['modelo']}_c{c['cor']}", None)
    e.instance_type = 'COLLECTION'
    e.instance_collection = bpy.data.collections.get(nome_var) if c["cor"] else bpy.data.collections["MOD_" + c["modelo"]]
    if e.instance_collection is None: e.instance_collection = bpy.data.collections["MOD_" + c["modelo"]]
    e.location = (c["x"], c["y"], c["z"]); e.rotation_euler = (0, 0, math.radians(c["yaw"]))
    e["grupo"] = c["grupo"]; col.objects.link(e)
print("casas", len(PLANO["casas"]))
