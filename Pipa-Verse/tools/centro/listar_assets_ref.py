import bpy
ref = r"D:\Pipa Verse\Pipa-Verse\cenarios\novo_mapa\02_correcoes_0310.blend"
with bpy.data.libraries.load(ref, link=False) as (src, dst):
    meshes = list(src.meshes); objs = list(src.objects); cols = list(src.collections); imgs = list(src.images)
import re, collections
print("meshes", len(meshes), "objetos", len(objs), "colecoes", len(cols), "imagens", len(imgs))
print("colecoes:", cols)
pref = collections.Counter(re.sub(r"[\.\d_]+$", "", m) for m in meshes)
print("prefixos de malha mais comuns:", pref.most_common(60))
print("malhas AbGLB/GLB/Poste/Caixa/Arvore/Palm/Vaso:", [m for m in meshes if re.search(r"(?i)abglb|glb|poste|caixa|arvore|palm|vaso|planta|toldo|lixeira|banco|placa", m)][:120])
print("imagens:", imgs[:60])
