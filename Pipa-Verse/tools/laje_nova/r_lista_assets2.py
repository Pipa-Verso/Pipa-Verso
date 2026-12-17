import bpy, re
ref = r"D:\Pipa Verse\Pipa-Verse\cenarios\novo_mapa\02_correcoes_0310.blend"
with bpy.data.libraries.load(ref, link=False) as (src, dst):
    ms = list(src.meshes)
for rx in (r"(?i)abglb|janela|porta|door|window", r"(?i)caixa", r"(?i)poste", r"(?i)vaso|ikea|fejka|monstera|yucca|dypsis", r"(?i)toldo"):
    l = [x for x in ms if re.search(rx, x)]
    l2 = [x for x in l if not re.match(r"Casa_G\d+_|Poste_\d+_", x)]
    print(rx, len(l), l2[:30])
