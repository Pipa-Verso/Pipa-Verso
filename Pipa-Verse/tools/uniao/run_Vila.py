import bpy, time
t0 = time.time()
p = r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Vila do Relo\Vila do Relo.blend"
QUER = ["Patamares_pedra", "Mapa_ChaoIrregular", "Mapa_EscadasBlender", "Mapa_EscadasLaje", "Mapa_EscadasFerro", "Mapa_Vasos",
        "Mapa_ModelosCenario", "Casas", "Rua", "Fiacao", "Mapa_Biruta", "Mapa_Barbearia"]          # sem Morro, Grama_antiga, MataEncosta
alvo = bpy.data.collections.get("Bairro_Vila") or bpy.data.collections.new("Bairro_Vila")
if alvo.name not in bpy.data.collections["Reelo_City"].children: bpy.data.collections["Reelo_City"].children.link(alvo)
with bpy.data.libraries.load(p, link=True) as (src, dst):
    dst.collections = [c for c in src.collections if c in QUER]
for c in dst.collections:
    if c is None: continue
    e = bpy.data.objects.new("Vila_" + c.name, None); e.instance_type = 'COLLECTION'; e.instance_collection = c
    alvo.objects.link(e)
print("Vila (referência, não exporta):", len(dst.collections), "coleções instanciadas na origem (%.0fs)" % (time.time() - t0))
bpy.context.preferences.filepaths.file_preview_type = 'NONE'; bpy.ops.wm.save_mainfile(); print("salvo (%.0fs)" % (time.time() - t0))
