# Arquivo de trabalho da energia (postes + fiação) da Laje Nova, 05/10/2026.
# O bairro entra LINKADO (só leitura): Laje_Nova.blend não é alterado; o que eu crio fica na coleção Energia_LajeNova.
import bpy
LN = r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Laje nova\Laje_Nova.blend"
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
with bpy.data.libraries.load(LN, link=True) as (src, dst):
    dst.collections = [c for c in src.collections]
filhos = set()
for c in dst.collections:
    if c: filhos |= {k.name for k in c.children}
for c in dst.collections:
    if c and c.name not in filhos: bpy.context.scene.collection.children.link(c)
print("coleções do bairro:", [c.name for c in dst.collections if c and c.name not in filhos])
bpy.ops.wm.save_as_mainfile(filepath=r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Laje nova\LN_Energia.blend")
