import bpy, re, collections
ref = r"D:\Pipa Verse\Pipa-Verse\cenarios\novo_mapa\02_correcoes_0310.blend"
with bpy.data.libraries.load(ref, link=False) as (src, dst):
    nomes = list(src.objects)
print("objetos", len(nomes))
pref = collections.Counter(re.sub(r"[\d_.]+$", "", n).split(".")[0] for n in nomes)
for k, v in pref.most_common(60): print(v, k)
