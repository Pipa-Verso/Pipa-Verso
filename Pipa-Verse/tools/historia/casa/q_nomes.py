import bpy, collections
ORIG = r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Vila do Relo\Vila do Relo.blend"
with bpy.data.libraries.load(ORIG, link=False) as (src, dst):
    nomes = list(src.objects)
c = collections.Counter(n.split("_")[0] + "_" + (n.split("_")[1] if "_" in n else "") for n in nomes)
print(len(nomes)); print([k for k, v in c.most_common(60)])
print([n for n in nomes if "G125" in n][:40])
