# 30/10/2026 — roupas das meninas: arquivo novo a partir do das camisetas Jotaz (corpos, esqueletos, guias) + moldes do catálogo
import bpy, sys, importlib, os
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import importar_pecas as ip, foto; importlib.reload(ip); importlib.reload(foto)
Q = r"D:/Pipa Verse/Pipa-Verse/Roupas/"
alvo = Q + "Meninas/Conjuntos_Jotaz.blend"
if os.path.normpath(bpy.data.filepath) != os.path.normpath(alvo):
    bpy.ops.wm.save_mainfile()
    bpy.ops.wm.open_mainfile(filepath=Q + "Quebrada/Camisetas_Jotaz.blend")
    bpy.ops.wm.save_as_mainfile(filepath=alvo)
print([c.name for c in bpy.data.collections])
CAND = [("WardrobeGear/9e0747efefb53aac", "crew_tee"), ("WardrobeGear/b0b7ace895beac01", "lilac_crop"), ("WardrobeGear/recdKfl1anPOkAgar", "vibrant_top"),
        ("WardrobeGear/rechwMnxZQqcvXKNz", "chill_vibe_shirt"), ("WardrobeGear/reciS6ILMbmoZGoyi", "chill_crop"), ("WardrobeGear/reclJ1R02WwjYOz42", "kawaii_shirt"),
        ("WardrobeGear/6538f0dabe74eb15", "yellow_tech_sh"), ("WardrobeGear/rec1BQvEWIPIilSev", "chill_vibes_sh"), ("WardrobeGear/rec69xgdAewpezcPl", "striped_sh"),
        ("WardrobeGear/rec8jpz6pTAwDpEUr", "picnic_sh"), ("WardrobeGear/rechNVVg1AlcDHHcX", "chill_sh"), ("WardrobeGear/recNZFf6ZbsFVzHla", "apricot_sh"),
        ("WardrobeGear/recSU3m2XlPygZmIC", "edgy_sh"), ("WardrobeGear/recvhfBXj6yQoYKjM", "vibe_sh"), ("WardrobeGear/receVoHecKcWxn2Kv", "lace_sh")]
pai = bpy.data.collections.get('Candidatos') or bpy.data.collections.new('Candidatos')
if pai.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(pai)
for i, (pid, nome) in enumerate(CAND):
    objs = ip.importar(pid, 'Cand_' + nome, False)
    c = bpy.data.collections['Cand_' + nome]
    if c.name in bpy.context.scene.collection.children: bpy.context.scene.collection.children.unlink(c); pai.children.link(c)
    for o in objs: o.location.x = (i % 6) * 0.7 - 1.75; o.location.z = -(i // 6) * 0.0; o.location.y = (i // 6) * 1.2
bpy.ops.wm.save_mainfile(); print('ok')
