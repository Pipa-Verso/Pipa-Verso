import bpy, re
REF = r"D:\Pipa Verse\Pipa-Verse\cenarios\novo_mapa\02_correcoes_0310.blend"
with bpy.data.libraries.load(REF, link=False, assets_only=False) as (src, dst):
    nomes = list(src.objects); malhas = list(src.meshes)
    for pad in ("palmeira", "Palm", "Poste_", "Bush", "SM_Foliage", "Tree_01_A", "Tree_02_B", "Tree_Willow", "AbGLB", "CaixaGLB", "Vaso_", "arvore", "Arvore", "Trave", "Caixa", "Objeto_", "Veiculo", "Degrau_C7", "Casa_G1_"):
        l = [n for n in nomes if n.startswith(pad)]
        print(f"{pad:12s} {len(l):4d}  {l[:8]}")
    print("MALHAS", len(malhas))
    for pad in ("palm", "Palm", "poste", "Poste", "bush", "Bush", "AbGLB", "Caixa", "fejka", "monstera", "yucca", "dypsis", "strelitzia", "brazilian"):
        l = [n for n in malhas if pad in n]
        print(f"  malha {pad:10s} {len(l):4d}  {l[:8]}")
    dst.objects = []
