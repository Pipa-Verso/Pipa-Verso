import bpy, re
ref = r"D:\Pipa Verse\Pipa-Verse\cenarios\novo_mapa\02_correcoes_0310.blend"
with bpy.data.libraries.load(ref, link=False) as (src, dst):
    meshes = list(src.meshes); objs = list(src.objects); mats = list(src.materials)
print("MALHAS chave:", [m for m in meshes if re.search(r"(?i)abglb|caixaglb|caixa d|glb|arvore|palm|tree|banco|lixeira|escada|degrau|corrim|mureta", m) and not m.startswith(("Poste_", "Objeto_", "EscadaMao", "VaoMureta"))])
print("OBJETOS chave:", [o for o in objs if re.search(r"(?i)^(AbGLB|CaixaGLB|PosteGLB|PlantaGLB|Modelo|arvore|palm|Escada_|EscadaLaje|EscadaFerro|Degrau_0)", o)][:80])
print("MATERIAIS:", mats[:150])
