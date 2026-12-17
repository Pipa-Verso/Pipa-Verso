import bpy, re, collections
ref = r"D:\Pipa Verse\Pipa-Verse\cenarios\novo_mapa\02_correcoes_0310.blend"
with bpy.data.libraries.load(ref, link=False) as (src, dst):
    ob = list(src.objects); me = list(src.meshes); co = list(src.collections)
print("colecoes", co)
for n in ob:
    if re.search(r"(?i)banc|bench|arvore|palm|tree|bush|planta|poste|lixeira|flor|grama|vaso|AbGLB|GLB|Modelo", n) and not re.search(r"LOD1\.\d|Casa_G|Vaso_\d", n):
        print("O", n)
print("--- malhas")
c = collections.Counter(re.sub(r"\.\d+$", "", n) for n in me)
for k, v in c.most_common(80): print(v, k)
